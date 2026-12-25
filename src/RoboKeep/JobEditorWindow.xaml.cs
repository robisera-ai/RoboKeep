using System.IO;
using System.Windows;
using Microsoft.Win32;
using RoboKeep.Core.Models;
using RoboKeep.Localization;
using RoboKeep.ViewModels;

namespace RoboKeep;

public partial class JobEditorWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly JobEditorViewModel _vm;
    private readonly string _originalSnapshot;
    // OnSave e' asincrono (controllo della destinazione fino a 8 s): in quell'attesa l'utente
    // puo' premere Salva di nuovo, Annulla o la X. Senza queste guardie la continuazione
    // impostava DialogResult su una finestra gia' chiusa: eccezione non gestita, app chiusa.
    private bool _saving;
    private bool _closed;

    public JobEditorWindow(BackupJob job, IEnumerable<CredentialEntry> credentials, IReadOnlyList<OtherJob> otherJobs)
    {
        InitializeComponent();
        _vm = new JobEditorViewModel(job, credentials, otherJobs);
        DataContext = _vm;
        // Fotografia dello stato iniziale: alla chiusura la confrontiamo con lo stato finale
        // per sapere se c'e' davvero qualcosa da perdere (vedi OnClosing).
        _originalSnapshot = Snapshot();
        Closing += OnClosing;
        Closed += (_, _) => _closed = true;
    }

    private string Snapshot()
    {
        try { return System.Text.Json.JsonSerializer.Serialize(_vm.Job); }
        catch { return ""; } // in caso di guaio non intrappoliamo l'utente nella finestra
    }

    // Avvisa prima di perdere modifiche non salvate, ma SOLO chiudendo con la X: Salva e Annulla
    // impostano DialogResult (true/false) e sono scelte esplicite, la X lo lascia null. E solo se
    // qualcosa e' davvero cambiato: un avviso che compare sempre si impara a ignorarlo.
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DialogResult is not null) return;
        if (Snapshot() == _originalSnapshot) return;
        var r = MessageBox.Show(Loc.Instance["Editor_DiscardConfirm"], Loc.Instance["Editor_DiscardTitle"],
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (r != MessageBoxResult.Yes) e.Cancel = true; // "No" -> resta nell'editor
    }

    private void OnBrowseSource(object sender, RoutedEventArgs e)
    {
        var path = BrowseFolder(_vm.Source);
        if (path is not null) _vm.Source = path;
    }

    private void OnBrowseDest(object sender, RoutedEventArgs e)
    {
        var path = BrowseFolder(_vm.Destination);
        if (path is not null) _vm.Destination = path;
    }

    private void OnUseThisDisk(object sender, RoutedEventArgs e) => _vm.UseCurrentVolume();

    private static string? BrowseFolder(string? initial)
    {
        var dlg = new OpenFolderDialog { Title = Loc.Instance["Editor_BrowseTitle"] };
        if (!string.IsNullOrWhiteSpace(initial) && Directory.Exists(initial))
            dlg.InitialDirectory = initial;
        return dlg.ShowDialog() == true ? dlg.FolderName : null;
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        if (_saving) return;                              // doppio clic o Invio ripetuto
        _saving = true;
        try
        {
            var error = _vm.Validate(out var tab);
            if (error is not null)
            {
                // Il campo sbagliato puo' stare in una scheda diversa da quella aperta: ci si va
                // prima di mostrare il messaggio, cosi' chiuso l'avviso lo si ha davanti.
                Tabs.SelectedIndex = (int)tab;
                MessageBox.Show(error, Loc.Instance["Common_MissingData"], MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // VSS richiede sorgente su volume NTFS locale: avvisa subito, non solo al run.
            // Solo informativo: il salvataggio prosegue (al run scatterà il fallback con avviso).
            if (_vm.Job.UseVss && !RoboKeep.Core.Services.VssEligibility.IsEligible(_vm.Job.Source))
            {
                MessageBox.Show(
                    Loc.Instance["Preflight_VssNotEligible"],
                    _vm.Job.Name,
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            if (!_closed) DialogResult = true;
        }
        finally
        {
            _saving = false;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        if (!_closed) DialogResult = false;
    }
}
