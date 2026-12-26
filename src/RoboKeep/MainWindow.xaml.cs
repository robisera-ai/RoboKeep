using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using H.NotifyIcon.Core;
using RoboKeep.Core.Models;
using RoboKeep.Core.Services;
using RoboKeep.Infra;
using RoboKeep.Localization;
using RoboKeep.ViewModels;

namespace RoboKeep;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly AppHost _host;
    private readonly MainViewModel _vm;

    // Tray: ultimo stato non minimizzato (per ripristinarlo) e flag di uscita in corso.
    private WindowState _restoreState = WindowState.Normal;
    private bool _exiting;
    private bool _trayHintShown;

    // Stato per il drag &amp; drop di riordino dei job (solo dalla maniglia).
    private JobViewModel? _dragItem;
    private Point _dragStart;
    private DragAdorner? _adorner;
    private AdornerLayer? _adornerLayer;
    private InsertionAdorner? _insertAdorner;
    private DataGridRow? _insertRow;
    private bool _insertBelow;

    // Ricalcolo della salute quando Windows segnala un disco collegato/scollegato: per un
    // programma di rotazione dischi e' l'evento chiave. Debounce perche' un singolo disco
    // genera piu' messaggi (volume + interfaccia) e da' anche al volume il tempo di montarsi.
    private const int WM_DEVICECHANGE = 0x0219;
    private const int DBT_DEVICEARRIVAL = 0x8000;
    private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
    private System.Windows.Threading.DispatcherTimer? _deviceRefresh;

    // Avviso di aggiornamento rimandato: l'app puo' essere partita nell'area di notifica, e la
    // finestra si centrerebbe su una finestra che non si vede.
    private bool _updatePostponed;
    // Ricontrollo a finestra aperta: senza di questo RoboKeep lasciato aperto per giorni non
    // ricontrollerebbe mai (il controllo parte solo all'apertura della finestra).
    private System.Windows.Threading.DispatcherTimer? _updateRecheck;

    public MainWindow()
    {
        _host = AppHost.Load();
        Loc.Instance.ApplyFromSetting(_host.Config.Settings.Language);
        InitializeComponent();
        _vm = new MainViewModel(_host);
        DataContext = _vm;
        Loaded += OnLoadedCheckUpdates;
        Loaded += OnLoadedScheduledTasks;

        // Il log viene riversato a blocchi (sul thread UI) per non ingolfare l'interfaccia.
        _vm.LogFlushed += text =>
        {
            LogBox.AppendText(text);
            LogBox.ScrollToEnd();
        };
        _vm.LogCleared += () => LogBox.Clear();

        // Avvia minimizzato nel tray se richiesto dalle impostazioni.
        if (_host.Config.Settings.StartMinimized)
        {
            WindowState = System.Windows.WindowState.Minimized;
            // Hide() qui non basta: l'app mostra la finestra dopo il costruttore, lasciando
            // il pulsante nella barra delle applicazioni. Nascondiamo a finestra gia mostrata.
            if (_host.Config.Settings.MinimizeToTray)
                Loaded += OnLoadedHideToTray;
        }
    }

    // Consenso una volta sola, poi controllo in background (mai dalla riga di comando: questa e'
    // la finestra). Se la rete manca, silenzio: l'utente non deve vedere errori all'avvio.
    // La finestra puo' partire nascosta nel tray: in quel caso la domanda si rimanda al primo
    // avvio visibile, perche' un MessageBox senza finestra a video sarebbe incomprensibile.
    private async void OnLoadedCheckUpdates(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedCheckUpdates;
        var s = _host.Config.Settings;
        if (s.UpdateCheck is null && IsVisible && WindowState != System.Windows.WindowState.Minimized)
        {
            var r = System.Windows.MessageBox.Show(this, Loc.Instance["Upd_Consent"], Loc.Instance["Upd_ConsentTitle"],
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            s.UpdateCheck = r == MessageBoxResult.Yes;
            _host.SaveConfig();
        }
        try
        {
            if (await _vm.CheckForUpdatesAsync(force: false) == MainViewModel.UpdateCheckOutcome.Available)
                ShowOrPostponeUpdateWindow();
        }
        catch { /* best-effort: nessun aggiornamento noto */ }

        // La cadenza la decide CheckForUpdatesAsync, quindi quasi tutti i giri non fanno rete.
        _updateRecheck = new System.Windows.Threading.DispatcherTimer
        {
            Interval = System.TimeSpan.FromHours(1),
        };
        _updateRecheck.Tick += OnUpdateRecheckTick;
        _updateRecheck.Start();
    }

    // L'avviso va mostrato solo a finestra davanti all'utente. Partiti nell'area di notifica, o
    // ridotti a icona, si aspetta la prima apertura: altrimenti l'avviso arriva addosso a chi
    // sta facendo altro, con sotto una finestra che non si vede.
    private void ShowOrPostponeUpdateWindow()
    {
        if (UpdateWindow.IsOnScreen(this))
        {
            UpdateWindow.ShowFor(this, _vm);
            return;
        }
        if (_updatePostponed) return;
        _updatePostponed = true;
        // Due strade per tornare a video: dall'area di notifica (Show, cambia IsVisible) e dalla
        // barra delle applicazioni (ripristino, cambia WindowState).
        IsVisibleChanged += OnShowUpdateWhenVisible;
        StateChanged += OnShowUpdateWhenRestored;
    }

    private void OnShowUpdateWhenVisible(object sender, DependencyPropertyChangedEventArgs e) => ShowPostponedUpdate();
    private void OnShowUpdateWhenRestored(object? sender, System.EventArgs e) => ShowPostponedUpdate();

    private void ShowPostponedUpdate()
    {
        if (!_updatePostponed || !UpdateWindow.IsOnScreen(this)) return;
        _updatePostponed = false;
        IsVisibleChanged -= OnShowUpdateWhenVisible;
        StateChanged -= OnShowUpdateWhenRestored;
        // La finestra appena tornata a video non ha ancora finito di disporsi: l'avviso si apre
        // al giro successivo del dispatcher, altrimenti si centra su misure non ancora valide.
        Dispatcher.BeginInvoke(new System.Action(() => UpdateWindow.ShowFor(this, _vm)));
    }

    // Ricontrollo ogni ora a finestra aperta. L'avviso non salta addosso durante un'operazione o
    // sopra un'altra finestra modale: in quel caso si riprova al giro dopo.
    private async void OnUpdateRecheckTick(object? sender, System.EventArgs e)
    {
        if (_vm.IsBusy || System.Windows.Interop.ComponentDispatcher.IsThreadModal) return;
        try
        {
            if (await _vm.CheckForUpdatesAsync(force: false) == MainViewModel.UpdateCheckOutcome.Available
                && !_vm.IsBusy && !System.Windows.Interop.ComponentDispatcher.IsThreadModal)
                ShowOrPostponeUpdateWindow();
        }
        catch { /* best-effort: nessun aggiornamento noto */ }
    }

    // L'elenco delle attivita' pianificate di Windows si legge in sottofondo: il pulsante
    // «Attivita' pianificate» resta spento finche' non si sa che ce n'e' almeno una. Niente
    // await: l'avvio della finestra non deve aspettare una lettura COM.
    // Se un job pianificato ha perso la sua attivita' (cancellata dall'Utilita' di
    // pianificazione o da un'altra copia), l'editor direbbe «giornaliera» e nulla partirebbe:
    // lo si chiede subito. Solo a finestra visibile: un MessageBox dal tray sarebbe incomprensibile.
    private async void OnLoadedScheduledTasks(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedScheduledTasks;
        var missing = await _vm.RefreshScheduledTasksAsync();
        if (missing.Count == 0 || !IsVisible || WindowState == System.Windows.WindowState.Minimized) return;

        var r = System.Windows.MessageBox.Show(this,
            string.Format(Loc.Instance["Tasks_MissingBody"], string.Join("\n", missing.Select(n => "- " + n))),
            Loc.Instance["Tasks_MissingTitle"], MessageBoxButton.YesNo, MessageBoxImage.Question);
        var jobs = _host.Config.Jobs.Where(j => missing.Contains(j.Name)).ToList();
        if (r == MessageBoxResult.Yes)
        {
            foreach (var job in jobs) TrySyncJobTask(job);
        }
        else
        {
            foreach (var job in jobs) job.Schedule = ScheduleKind.None;
            _host.SaveConfig();
            _vm.ReloadJobs();
            _ = _vm.RefreshScheduledTasksAsync();
        }
    }

    // Avvio minimizzato: nasconde nel tray dopo che la finestra e stata mostrata,
    // cosi non resta il pulsante nella barra delle applicazioni.
    private void OnLoadedHideToTray(object sender, System.Windows.RoutedEventArgs e)
    {
        Loaded -= OnLoadedHideToTray;
        Hide();
        // Avviso "partito nel tray" con un piccolo ritardo: chiamare ShowNotification durante
        // Loaded destabilizza l'avvio (H.NotifyIcon); a regime e' sicuro come il toast di fine job.
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = System.TimeSpan.FromSeconds(2) };
        timer.Tick += (s, _) =>
        {
            timer.Stop();
            if (_trayHintShown) return;
            _trayHintShown = true;
            NotificationGuard.TryShow(() => TrayIcon.ShowNotification(
                Loc.Instance["Tray_StartedTitle"],
                Loc.Instance["Tray_StartedBody"],
                NotificationIcon.Info));
        };
        timer.Start();
    }

    // Aggancia il message loop della finestra per intercettare i cambi di disco di Windows.
    protected override void OnSourceInitialized(System.EventArgs e)
    {
        base.OnSourceInitialized(e);
        _deviceRefresh = new System.Windows.Threading.DispatcherTimer
        {
            Interval = System.TimeSpan.FromMilliseconds(800),
        };
        _deviceRefresh.Tick += (_, _) =>
        {
            _deviceRefresh!.Stop();
            _vm.ReloadLastResults(); // ricalcola icone di salute e "in attesa" col disco attuale
        };
        (System.Windows.Interop.HwndSource.FromVisual(this) as System.Windows.Interop.HwndSource)
            ?.AddHook(WndProc);
    }

    private System.IntPtr WndProc(System.IntPtr hwnd, int msg, System.IntPtr wParam, System.IntPtr lParam, ref bool handled)
    {
        if (msg == WM_DEVICECHANGE)
        {
            var evt = wParam.ToInt32();
            if (evt == DBT_DEVICEARRIVAL || evt == DBT_DEVICEREMOVECOMPLETE)
            {
                // Riavvia il debounce: l'ultimo messaggio della raffica vince.
                _deviceRefresh?.Stop();
                _deviceRefresh?.Start();
            }
        }
        return System.IntPtr.Zero;
    }

    // Con "riduci nel tray" attivo, la X nasconde nel tray invece di chiudere.
    // L'uscita vera passa da tray -> Esci, che imposta _exiting prima di Shutdown.
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_exiting && _host.Config.Settings.MinimizeToTray)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        base.OnClosing(e);
    }

    // Alla chiusura della finestra distrugge l'icona del tray: evita che resti un "fantasma"
    // nell'area di notifica dopo la chiusura normale.
    protected override void OnClosed(System.EventArgs e)
    {
        _exiting = true;
        TrayIcon.Dispose();
        _diskHealth?.Close();                             // finestra indipendente: non si chiude da sola
        base.OnClosed(e);
    }

    // Minimizza nel tray invece di mostrare la barra delle applicazioni (se abilitato).
    protected override void OnStateChanged(System.EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState != System.Windows.WindowState.Minimized)
            _restoreState = WindowState;                 // ricorda l'ultimo stato non minimizzato
        else if (_host.Config.Settings.MinimizeToTray && IsVisible)
            HideToTray();                                 // IsVisible evita il doppio Hide all'avvio
    }

    // Nasconde la finestra nel tray e, solo la prima volta nella sessione, avvisa che l'app resta attiva.
    private void HideToTray()
    {
        Hide();
        if (_trayHintShown) return;
        _trayHintShown = true;
        NotificationGuard.TryShow(() => TrayIcon.ShowNotification(
            Loc.Instance["Tray_StillRunningTitle"],
            Loc.Instance["Tray_StillRunningBody"],
            NotificationIcon.Info));
    }

    // ----- Gestori icona nel tray -----

    private void OnTrayShow(object sender, System.EventArgs e)
    {
        Show();
        WindowState = _restoreState;                      // ripristina Normal o Maximized, non forza Normal
        Activate();
    }

    // Se qualcosa sta gia' girando la voce non annulla: apre la finestra, dove si vede cosa.
    private void OnTrayRunAll(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_vm.IsBusy) { OnTrayShow(sender, e); return; }
        _vm.RunAllFromTray();
    }

    private void OnTrayExit(object sender, System.Windows.RoutedEventArgs e)
    {
        _exiting = true;
        System.Windows.Application.Current.Shutdown();    // OnClosed distrugge l'icona (no doppio dispose)
    }

    /// <summary>Mostra una notifica toast tramite l'icona del tray. false se Windows l'ha rifiutata:
    /// il backup e' andato com'e' andato, la notifica e' solo un avviso in piu'.</summary>
    internal bool ShowJobToast(string title, string message)
    {
        if (_exiting) return true;
        return NotificationGuard.TryShow(() => TrayIcon.ShowNotification(title, message, NotificationIcon.Info));
    }

    // SelectedItems di DataGrid non e' una proprieta' di dipendenza e non si puo' associare: le
    // righe evidenziate si passano al view model a ogni cambio. Senza questo la griglia lasciava
    // selezionarne piu' d'una ma «Avvia selezionato» ne faceva partire una sola, in silenzio.
    private void OnGridSelectionChanged(object sender, SelectionChangedEventArgs e) =>
        _vm.SetSelectedJobs(JobsGrid.SelectedItems.OfType<JobViewModel>());

    // Ordinamento per intestazione: riordina FISICAMENTE la collezione (vedi MainViewModel.SortJobs)
    // invece di applicare un ordinamento di vista. Così l'ordine visibile coincide sempre con quello
    // reale e il riordino manuale via drag & drop resta visibile (un ordinamento di vista lo nasconderebbe).
    private void OnGridSorting(object sender, DataGridSortingEventArgs e)
    {
        var path = e.Column.SortMemberPath;
        if (string.IsNullOrEmpty(path)) return;

        // Toggle: se la colonna era già crescente passa a decrescente, altrimenti crescente.
        var direction = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;

        _vm.SortJobs(path, direction == ListSortDirection.Ascending);

        // Gestiamo a mano la freccetta: solo la colonna attiva la mostra.
        foreach (var c in JobsGrid.Columns) c.SortDirection = null;
        e.Column.SortDirection = direction;
        e.Handled = true; // niente ordinamento di vista: l'ordine fisico è già stato applicato
    }

    // ----- Riordino dei job via drag & drop -----

    // Il drag parte SOLO dalla maniglia (≡), non dall'intera riga.
    private void OnDragHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(null);
        _dragItem = (sender as FrameworkElement)?.DataContext as JobViewModel;
    }

    // Permette di DESELEZIONARE: un clic su una riga già selezionata la deseleziona,
    // e un clic nell'area vuota azzera la selezione. Senza interferire con doppio clic
    // (modifica), trascinamento dalla maniglia e switch Attivo.
    private void OnGridPreviewLeftDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 1) return; // lascia passare il doppio clic (modifica)

        var src = e.OriginalSource as DependencyObject;

        // I clic sulle intestazioni di colonna non toccano la selezione (servono all'ordinamento).
        if (FindAncestor<System.Windows.Controls.Primitives.DataGridColumnHeader>(src) is not null)
            return;

        var row = FindAncestor<DataGridRow>(src);
        if (row is null)
        {
            JobsGrid.SelectedItem = null; // clic nell'area vuota
            return;
        }

        if (!row.IsSelected) return; // selezione normale di una riga non ancora selezionata

        // Non deselezionare se il clic è sulla maniglia (col. 0) o sullo switch Attivo (col. 1),
        // che hanno una loro interazione.
        var cell = FindAncestor<DataGridCell>(src);
        if (cell is not null && JobsGrid.Columns.Count >= 2 &&
            (cell.Column == JobsGrid.Columns[0] || cell.Column == JobsGrid.Columns[1]))
            return;

        JobsGrid.SelectedItem = null; // riga già selezionata: il clic la deseleziona
        e.Handled = true;
    }

    private void OnGridMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragItem is null)
            return;

        var pos = e.GetPosition(null);
        if (Math.Abs(pos.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(pos.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        // "Fantasma" semitrasparente della riga trascinata.
        if (JobsGrid.ItemContainerGenerator.ContainerFromItem(_dragItem) is DataGridRow row)
        {
            _adornerLayer = AdornerLayer.GetAdornerLayer(JobsGrid);
            if (_adornerLayer is not null)
            {
                _adorner = new DragAdorner(JobsGrid, row, row.RenderSize);
                _adornerLayer.Add(_adorner);
            }
        }

        try
        {
            DragDrop.DoDragDrop(JobsGrid, _dragItem, DragDropEffects.Move);
        }
        finally
        {
            if (_adorner is not null && _adornerLayer is not null)
                _adornerLayer.Remove(_adorner);
            ClearInsertion();
            _adorner = null;
            _adornerLayer = null;
            _dragItem = null;
        }
    }

    private void OnGridDragOver(object sender, DragEventArgs e)
    {
        e.Effects = _dragItem is not null ? DragDropEffects.Move : DragDropEffects.None;
        if (_dragItem is not null)
        {
            var p = e.GetPosition(JobsGrid);
            _adorner?.SetPosition(p.X + 10, p.Y - 6);
            UpdateInsertion(p);
        }
        e.Handled = true;
    }

    private void OnGridDrop(object sender, DragEventArgs e)
    {
        // _dragItem è ancora valido qui (DoDragDrop è modale); viene azzerato nel finally.
        if (_dragItem is not null && _insertRow?.Item is JobViewModel target)
        {
            _vm.MoveJobToGap(_dragItem, target, _insertBelow);
            // Un riordino manuale rompe l'ordine per colonna: la freccetta non sarebbe più veritiera.
            foreach (var c in JobsGrid.Columns) c.SortDirection = null;
        }
    }

    // Aggiorna la linea di inserimento in base alla riga e alla metà (sopra/sotto) sotto il cursore.
    private void UpdateInsertion(Point gridPoint)
    {
        var row = FindAncestor<DataGridRow>(JobsGrid.InputHitTest(gridPoint) as DependencyObject);
        if (row is null) { ClearInsertion(); return; }

        var rel = JobsGrid.TranslatePoint(gridPoint, row);
        var below = rel.Y > row.ActualHeight / 2;
        if (ReferenceEquals(row, _insertRow) && below == _insertBelow) return;

        ClearInsertion();
        var layer = AdornerLayer.GetAdornerLayer(row);
        if (layer is null) return;
        _insertRow = row;
        _insertBelow = below;
        _insertAdorner = new InsertionAdorner(row, below);
        layer.Add(_insertAdorner);
    }

    private void ClearInsertion()
    {
        if (_insertAdorner is not null && _insertRow is not null)
            AdornerLayer.GetAdornerLayer(_insertRow)?.Remove(_insertAdorner);
        _insertAdorner = null;
        _insertRow = null;
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null and not T)
            current = VisualTreeHelper.GetParent(current);
        return current as T;
    }

    private void OnNewJob(object sender, RoutedEventArgs e)
    {
        // Creazione guidata; "Salta" restituisce ResultJob = null -> editor vuoto come prima.
        var wizard = new JobWizardWindow(OtherJob.From(_vm.Jobs.Select(j => j.Model), self: null),
            _host.Config.Credentials) { Owner = this };
        if (wizard.ShowDialog() != true)
            return;

        if (wizard.ResultJob is { } fromWizard)
        {
            // Credenziale di rete chiesta dal wizard: si crea qui (cifratura DPAPI) e si assegna
            // al job, cosi' il backup su share funziona senza passare da Impostazioni.
            if (wizard.NewCredential is { } cred)
            {
                var entry = new CredentialEntry
                {
                    Id = NetworkShare.SuggestId(cred.Share, _host.Config.Credentials.Select(c => c.Id)),
                    Host = cred.Share,
                    User = cred.User,
                    PasswordProtected = _host.Credentials.Protect(cred.Password),
                };
                _host.Config.Credentials.Add(entry);
                fromWizard.CredentialId = entry.Id;
            }

            // Il wizard ha gia' raccolto tutto: il job si salva SUBITO (lista, config, attivita'
            // pianificata, disco associato) e resta selezionato nella lista. Niente editor dopo:
            // chi vuole rivederlo apre le impostazioni. Prima il salvataggio dipendeva dal "Salva"
            // dell'editor: chi usciva convinto di aver finito perdeva il job appena creato.
            JobVolumeAssociation.ToCurrentDisk(fromWizard);
            var jvm = new JobViewModel(fromWizard);
            _vm.Jobs.Add(jvm);
            _vm.SelectedJob = jvm;
            _vm.PersistJobs();
            TrySyncJobTask(fromWizard);
            return;
        }

        // "Salta e configura a mano": editor vuoto, il job nasce solo con "Salva".
        var job = new BackupJob { Name = Loc.Instance["Editor_NewJobName"] };
        if (ShowEditor(job, self: null))
        {
            // Job nuovo → lo leghiamo al disco attualmente collegato: è il lato "job nuovo"
            // della regola di associazione. Solo se non già associato: cambiando la destinazione
            // nell'editor l'ha già fatto. In modifica (OnEditJob) NON si associa mai: riassociare
            // un job esistente è la falla che la regola impedisce.
            if (string.IsNullOrEmpty(job.DestinationVolumeId))
                JobVolumeAssociation.ToCurrentDisk(job);
            _vm.Jobs.Add(new JobViewModel(job));
            _vm.PersistJobs();
            TrySyncJobTask(job);
        }
    }

    private void OnEditJob(object sender, RoutedEventArgs e)
    {
        var selected = _vm.SelectedJob;
        if (selected is null) return;
        if (RefuseWhileBusy()) return;

        var oldName = selected.Model.Name;

        // Modifica su una copia: se l'utente annulla, l'originale resta intatto.
        var clone = selected.Model.Clone();
        if (ShowEditor(clone, self: selected.Model))
        {
            clone.CopyInto(selected.Model);
            selected.RefreshAll();
            _vm.PersistJobs();
            if (oldName != selected.Model.Name)
                TryRemoveJobTask(oldName); // rinomina: via l'attività col vecchio nome
            TrySyncJobTask(selected.Model);
        }
    }

    private void OnDeleteJob(object sender, RoutedEventArgs e)
    {
        var selected = _vm.SelectedJob;
        if (selected is null) return;
        if (RefuseWhileBusy()) return;

        var confirm = MessageBox.Show(
            string.Format(Loc.Instance["Delete_Confirm"], selected.Name),
            Loc.Instance["Common_Confirm"],
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm == MessageBoxResult.Yes)
        {
            _vm.Jobs.Remove(selected);
            _vm.PersistJobs();
            TryRemoveJobTask(selected.Name);
        }
    }

    private void OnShowHistory(object sender, RoutedEventArgs e)
    {
        var win = new HistoryWindow(_host, _vm.SelectedJob?.Name) { Owner = this };
        win.ShowDialog();
    }

    // La salute dei dischi e' modeless come la guida: la lettura chiede l'autorizzazione di
    // amministratore e puo' durare qualche secondo, ma non deve bloccare il resto dell'app.
    // Senza Owner: una finestra posseduta resta sempre sopra la principale e, centrata su di
    // essa, la copre rendendola di fatto inutilizzabile. Indipendente, la principale puo'
    // tornare in primo piano; alla chiusura dell'app la chiude OnClosed.
    // Una sola istanza: se e' gia' aperta la porta in primo piano invece di duplicarla.
    private DiskHealthWindow? _diskHealth;

    private void OnDiskHealth(object sender, RoutedEventArgs e)
    {
        if (_diskHealth is { IsLoaded: true }) { _diskHealth.Activate(); return; }
        _diskHealth = new DiskHealthWindow(_host) { WindowStartupLocation = WindowStartupLocation.CenterScreen };
        _diskHealth.Closed += (_, _) => _diskHealth = null;
        _diskHealth.Show();
    }

    // Riattiva i dischi messi a riposo per un errore hardware: l'utente dichiara di averli
    // controllati. Conferma esplicita: riabilitare un disco che sta cedendo e' peggio del blocco.
    private void OnReenableDisks(object sender, RoutedEventArgs e)
    {
        // La conferma elenca i dischi: con piu' dischi in rotazione si deve sapere QUALE si riabilita.
        var ok = System.Windows.MessageBox.Show(
            _vm.FaultedDisksSummary + Environment.NewLine + Environment.NewLine + Loc.Instance["Main_ReenableDisksConfirm"],
            Loc.Instance["Main_ReenableDisks"], MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (ok != MessageBoxResult.Yes) return;
        _host.FaultedDisks.Clear();
        _vm.ReloadLastResults();
    }

    // Apre in Esplora risorse la cartella dei log salvati. I log stanno nella cartella dati
    // (%APPDATA%\RoboKeep\logs), non accanto all'eseguibile: senza un pulsante non li trova nessuno.
    // Si apre la radice con il giorno piu' recente gia' selezionato; se non c'e' ancora nessun log
    // si crea e si apre la radice vuota, cosi' il pulsante non "non fa niente".
    private void OnOpenLogFolder(object sender, RoutedEventArgs e)
    {
        try
        {
            var root = _host.Config.Settings.LogRoot;
            System.IO.Directory.CreateDirectory(root);
            var latest = LogService.LatestLogFolder(root);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = latest == root ? $"\"{root}\"" : $"/select,\"{latest}\"",
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, Loc.Instance["Main_OpenLogs"],
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // La guida e' modeless (non blocca l'app): puoi seguirla mentre configuri i job. Una sola
    // istanza: se e' gia' aperta la porta in primo piano invece di duplicarla.
    private GuideWindow? _guide;

    private void OnOpenGuide(object sender, RoutedEventArgs e) => OpenGuide();

    // I pulsanti «...» e «Strumenti» aprono il proprio ContextMenu sotto di se' anche col
    // clic sinistro: e' il menu a tendina, senza un controllo in piu' da imparare.
    private void OnOpenButtonMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement button || button.ContextMenu is not { } menu) return;
        menu.PlacementTarget = button;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OpenGuide()
    {
        if (_guide is { IsLoaded: true }) { _guide.Activate(); return; }
        _guide = new GuideWindow { Owner = this };
        _guide.Closed += (_, _) => _guide = null;
        _guide.Show();
    }

    // F1: apre la guida, la scorciatoia universale di Windows per l'aiuto.
    protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.F1) { OpenGuide(); e.Handled = true; }
        base.OnPreviewKeyDown(e);
    }

    private void OnBrowseVersions(object sender, RoutedEventArgs e)
    {
        var selected = _vm.SelectedJob;
        if (selected is null) return;
        var job = selected.Model;
        if (!job.Versioned) return;

        var win = new SnapshotsWindow(job, _host.LockFolder,
            OtherJob.From(_vm.Jobs.Select(j => j.Model), self: job)) { Owner = this };
        win.ShowDialog();
    }

    private void OnRestore(object sender, RoutedEventArgs e)
    {
        var selected = _vm.SelectedJob;
        if (selected is null) return;
        var job = selected.Model;
        if (!job.Versioned) return;

        new RestoreWindow(job, _host.LockFolder, OtherJob.From(_vm.Jobs.Select(j => j.Model), self: job))
            { Owner = this }.ShowDialog();
    }

    private void OnSettings(object sender, RoutedEventArgs e)
    {
        var win = new SettingsWindow(_host, _vm) { Owner = this };
        if (win.ShowDialog() == true)
        {
            _host.SaveConfig();
            _vm.ReloadJobs(); // dopo un import la lista puo' essere completamente diversa
        }
        else
        {
            // Annulla: le Impostazioni scrivono direttamente sull'oggetto in memoria (la lingua
            // si applica al volo). Si rilegge la config dal disco, cosi' niente resta a meta'.
            _host.ReloadConfig();
            Loc.Instance.ApplyFromSetting(_host.Config.Settings.Language);
            _vm.ReloadJobs();
        }

        // Le Impostazioni creano e cancellano l'attivita' di «Avvia tutti», e un import
        // risincronizza quelle dei job: l'elenco delle attivita' puo' essere cambiato.
        _ = _vm.RefreshScheduledTasksAsync();
    }

    /// <param name="self">Il job che si sta modificando (escluso dal controllo delle destinazioni,
    /// riconosciuto per riferimento perche' i nomi non sono unici); null per un job nuovo.</param>
    private bool ShowEditor(BackupJob job, BackupJob? self)
    {
        var win = new JobEditorWindow(job, _host.Config.Credentials,
            OtherJob.From(_vm.Jobs.Select(j => j.Model), self)) { Owner = this };
        return win.ShowDialog() == true;
    }

    /// <summary>Durante un backup, una verifica o i controlli pre-avvio i job non si modificano ne'
    /// si eliminano: anche quelli ancora in coda in «Avvia tutti» girerebbero con i dati vecchi, o
    /// girerebbero dopo essere stati eliminati. true se ha rifiutato (e l'ha detto).</summary>
    private bool RefuseWhileBusy()
    {
        if (!_vm.IsBusy) return false;
        MessageBox.Show(Loc.Instance["Main_BusyNoEdit"], Loc.Instance["Main_Title"],
            MessageBoxButton.OK, MessageBoxImage.Information);
        return true;
    }

    private void TrySyncJobTask(BackupJob job)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null) return;
            new SchedulerService().SyncJobTask(job, exe);
        }
        catch (Exception ex)
        {
            MessageBox.Show(string.Format(Loc.Instance["Sched_Error"], ex.Message),
                job.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            // L'attivita' puo' essere appena nata o appena sparita: il pulsante deve saperlo.
            _ = _vm.RefreshScheduledTasksAsync();
        }
    }

    private void TryRemoveJobTask(string jobName)
    {
        try { new SchedulerService().RemoveJobTask(jobName); } catch { }
        _ = _vm.RefreshScheduledTasksAsync();
    }

    // Le attivita' di Windows sono una finestra modale come la cronologia: e' un elenco breve
    // su cui si decide (elimina / lascia), non qualcosa da tenere aperto mentre si lavora.
    private void OnScheduledTasks(object sender, RoutedEventArgs e)
    {
        var win = new ScheduledTasksWindow(_host) { Owner = this };
        win.ShowDialog();
        // Eliminare l'attivita' di un job gli toglie la pianificazione: l'elenco va riletto.
        if (win.JobsChanged) _vm.ReloadJobs();
        // Dentro si possono eliminare attivita': l'ultima eliminata puo' spegnere il pulsante.
        _ = _vm.RefreshScheduledTasksAsync();
    }
}
