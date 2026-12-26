# Impostazioni

Le **Impostazioni** raccolgono le scelte che valgono per tutta l'app, non per un singolo job. Le apri dalla barra in alto. Ecco cosa trovi.

## Lingua

RoboKeep parla **cinque lingue**: italiano, inglese, spagnolo, francese, tedesco. Scegli la tua e l'interfaccia cambia subito.

## Log e cartelle

- **Cartella dei log**: dove RoboKeep archivia i registri di ogni esecuzione.
- **Giorni di ritenzione**: per quanti giorni conservare i log prima della pulizia automatica.
- **Cartella temporanea**: lo spazio di lavoro che l'app usa durante le operazioni.

## Cifratura delle credenziali (DPAPI)

Le password (share di rete, mittente email) sono cifrate con **DPAPI di Windows**, mai in chiaro. Qui scegli l'**ambito** della cifratura:

- **A livello macchina** (predefinito): qualsiasi account sul PC può decifrarle. Serve così perché le **attività pianificate** possano leggere le credenziali e girare ad app chiusa.
- **Per-utente**: solo il tuo account può decifrarle. Consigliato su un **PC condiviso**, dove altri utenti non devono poterle leggere.

> Se cambi questa opzione, le password già salvate vengono **ricifrate in automatico** con il nuovo ambito. Non devi reinserirle.

## Copia della configurazione sui dischi di backup

La casella **«Salva una copia della configurazione sui dischi di backup»** (attiva di default) fa sì che, dopo ogni backup riuscito, RoboKeep scriva nella **radice del disco di destinazione** una cartella **`RoboKeep-config`** con due file:

- **`config.json`**: la configurazione completa — job, esclusioni, pianificazioni, impostazioni ed email — nello stesso formato di *Esporta configurazione*;
- **`LEGGIMI.txt`**: in italiano e in inglese, che cos'è quella cartella, da quale PC arriva, quando è stata scritta e come si ripristina.

Serve a un caso solo, ma decisivo: **il PC non c'è più**. Con il disco in mano hai i file *e* i job; installi RoboKeep sul PC nuovo, apri *Impostazioni → Generale → Importa configurazione* (accanto a questa casella, insieme a *Esporta configurazione* per farne una copia a mano quando vuoi), scegli quel `config.json` e ritrovi tutto com'era. Senza la copia, i job andrebbero rifatti a memoria.

Cose da sapere:

- una copia **per disco**, riscritta a ogni backup riuscito: se più job scrivono sullo stesso disco, vince l'ultimo che finisce;
- le **password** (share di rete, email) **non vengono copiate**: su un altro PC non sarebbero comunque leggibili (sono cifrate per quel PC), quindi non ha senso farle viaggiare. Dopo l'importazione le reinserisci una volta, il resto torna da sé;
- le destinazioni **di rete** sono escluse: la copia riguarda il disco che stacchi e porti via, non la radice di un server;
- nessun mirror la cancella, perché sta **fuori** dalle cartelle dei job; e se un job ha come destinazione la radice stessa del disco, RoboKeep esclude `RoboKeep-config` dalla copia per non farla rimuovere;
- se la copia non riesce (disco in sola lettura, spazio finito, permessi) resta solo una riga nel log: **il backup dei file non fallisce per questo**.

## Notifiche

Nella scheda **Affidabilità** attivi le **notifiche toast** di fine lavoro. I dettagli sono nel capitolo *Notifiche ed email*.

## Finestra

In fondo alla scheda **Generale**, sotto **Finestra**, decidi come si comporta RoboKeep quando lo chiudi e quando lo apri: **«Riduci a icona nell'area di notifica»** lo lascia girare accanto all'orologio invece di chiuderlo, e **«Avvia minimizzato»** — attivabile solo con la prima accesa — lo fa partire già nell'area di notifica, senza finestra. Spegnendo la prima si spegne anche la seconda, così non resta attiva una scelta che non puoi più vedere. I dettagli sono nel capitolo *Notifiche ed email*.

## Avviso di backup fermo

La soglia **«avvisa se un backup è fermo da N giorni»** fa comparire un'icona d'allerta sui job che non girano da troppo tempo. Imposta **0** per non ricevere mai questo avviso.

## Spazio libero e pulizia delle versioni

Nella scheda **Affidabilità**, il campo **«Spazio libero minimo in destinazione (MB)»** (10 240, cioè 10 GB, di default) è la soglia sotto la quale RoboKeep considera il disco di backup a corto di spazio: il controllo pre-avvio lo segnala prima di partire. Il default era 1 024 MB nelle versioni precedenti: se l'avevi lasciato così com'era, diventa 10 240 la prima volta che questa versione legge la tua configurazione; un valore che avevi scelto tu resta invariato.

Sotto c'è la casella **«Quando il disco di backup è pieno, cancella le versioni più vecchie per far posto (mai l'ultima)»**, **spenta di default**. Attiva, prima di ogni backup con versioni RoboKeep confronta lo spazio libero con quella soglia e, se è sotto, cancella la versione più vecchia di quel job, ricontrolla lo spazio e continua finché torna sopra la soglia o resta solo la versione più recente, che non si tocca mai (e il backup in `current` non si tocca comunque). Ogni cancellazione è una riga nel log, con il nome della versione rimossa e quanto ha liberato. Ne parla anche il capitolo *Le versioni*, alla voce «Quando il disco è pieno».

## Aggiornamenti

La casella **«Cerca aggiornamenti automaticamente»** decide se RoboKeep controlla da solo l'esistenza di una versione nuova: una richiesta a `api.github.com` all'avvio e poi, se lasci l'app aperta, al massimo una volta al giorno. Se un tentativo non riesce (rete assente, GitHub non raggiungibile) riprova dopo due ore invece di aspettare il giorno dopo. Se trova una versione più recente, si apre una finestra con **Novità**, **Scarica** e **Più tardi**. Spenta, RoboKeep non contatta mai GitHub di sua iniziativa.

Nella scheda **Info** trovi anche il pulsante **«Controlla ora»**, che fa la verifica subito — funziona anche a casella spenta, perché è un'azione esplicita che decidi tu lì per lì. Il risultato compare sotto il pulsante: *sei aggiornato*, oppure *è disponibile la versione X* (e la finestra dell'aggiornamento si apre sopra le Impostazioni), oppure *controllo non riuscito* se manca la rete o GitHub non è raggiungibile.

## Salute dischi

La voce **«Salute dischi»**, nel menu *Strumenti* della finestra principale, legge lo SMART di ogni disco fisico e mostra un verdetto spiegato. Per i dischi SATA e USB serve una richiesta di amministratore, una per ogni lettura; il pulsante **Aggiorna** nella finestra ripete la lettura. Il significato dei valori è nel capitolo *Risoluzione problemi*.

## Attività pianificate

La voce **«Attività pianificate»**, nel menu *Strumenti* accanto a *Salute dischi*, mostra le attività che RoboKeep ha registrato nell'Utilità di pianificazione di Windows: una per ogni job con una pianificazione, più quella di *Avvia tutti*. Di ciascuna leggi il job collegato, la prossima esecuzione, l'ultima e il suo esito, e il comando registrato. Le attività **orfane** — quelle senza più un job, o che lanciano un'altra copia di RoboKeep — sono evidenziate e si possono **eliminare** da qui; eliminando l'attività di un job ancora esistente, il job resta senza pianificazione automatica. Non si modifica niente: la pianificazione si cambia nell'editor del job, che riscrive l'attività al salvataggio. Evita di cancellare o ritoccare le attività di RoboKeep direttamente nell'Utilità di pianificazione di Windows: job e attività andrebbero fuori sincrono. Il pulsante è spento quando non c'è nessuna attività di RoboKeep.

## Esporta e importa configurazione

Puoi salvare tutta la tua configurazione in un file e ricaricarla altrove.

- **Esporta**: scrive impostazioni e job in un file.
- **Importa**: prima **convalida** il file; poi salva una **copia di sicurezza** della configurazione attuale; infine **risincronizza le attività pianificate** con i nuovi job.

## Dove vivono le impostazioni

Tutto risiede in **`%APPDATA%\RoboKeep`**, così sopravvive agli aggiornamenti dell'app. In **modalità portatile**, invece, sta nella cartella dell'app.
