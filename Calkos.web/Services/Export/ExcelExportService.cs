using Calkos.web.Helpers;
using Calkos.web.Models.Dashboard;
using Calkos.web.Models.Prospetti;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Spreadsheet;
using Humanizer;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Globalization;

namespace Calkos.web.Services.Export
{
    public class ExcelExportService
    {
        // ============================================================
        //  CREA FILE EXCEL IN MEMORIA
        // ============================================================
        // ============================================================================
        //  CREA FILE EXCEL PER I CLIENTI
        //  - Genera una tabella formattata con header, bordi e numeri corretti
        //  - Formattazione professionale: colonne auto-fit, totali in grassetto
        // ============================================================================


        // Excel/ClosedXML non rappresenta date precedenti al 01/01/1900 (serial date): oltre il limite solleva OverflowException.
        private static readonly DateTime DataMinimaExcel = new(1900, 1, 1);

        public byte[] CreaExcelClienti(List<RigaCliente> righe, string titolo)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Clienti");

            // 1) TITOLO DEL REPORT
            // Usiamo 3 come ultima colonna perché la quarta è commentata
            ExcelHelper.SetTitolo(ws, titolo, 1, 3);

            // 2) HEADER DELLA TABELLA (Riga 3)
            ws.Cell(3, 1).Value = "Cliente";
            ws.Cell(3, 2).Value = "Quantità";
            ws.Cell(3, 3).Value = "Importo";

            // Applichiamo lo stile solo alle 3 colonne effettive
            ws.Range(3, 1, 3, 3).Style
                .Font.SetBold()
                .Fill.SetBackgroundColor(XLColor.LightGray)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin);

            int row = 4;

            // 3) RIGHE DELLA TABELLA
            foreach (var r in righe)
            {
                ws.Cell(row, 1).Value = r.NomeCliente;
                ws.Cell(row, 2).Value = r.Quantita;
                ws.Cell(row, 3).Value = r.CommissioniTotali;

                // Formattazione celle numeriche 
                ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0.00"; //"#,##0";Quantità Quantità come intero //"#,##0"; Con decimali  "#,##0.00"
                ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";//Importo con 2 decimali

                // Bordo solo per le 3 colonne popolate
                ws.Range(row, 1, row, 3).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);

                row++;
            }

            // 4) RIGA TOTALI
            ws.Cell(row, 1).Value = "TOTALE";
            ws.Cell(row, 1).Style.Font.SetBold();

            ws.Cell(row, 2).FormulaA1 = $"=SUM(B4:B{row - 1})";
            ws.Cell(row, 3).FormulaA1 = $"=SUM(C4:C{row - 1})";

            // Stile riga totali (solo colonne 1-3)
            ws.Range(row, 1, row, 3).Style
                .Font.SetBold()
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin);

            ws.Cell(row, 2).Style.NumberFormat.Format =  "#,##0.00"; // Quantità come intero = "#,##0" // Quantità Con decimali = "#,##0.00"
            ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";//Importo con 2 decimali

            // 5) AUTO-FIT E SALVATAGGIO
            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            return stream.ToArray();
        }

        // ============================================================================
        //  CREA FILE EXCEL PER GLI AGENTI
        //  - Stessa formattazione dei clienti
        //  - Cambia solo la prima colonna (Agente)
        // ============================================================================
        public byte[] CreaExcelAgenti(List<RigaCliente> righe, string titolo)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Agenti");

            // ============================================================
            // 1) TITOLO DEL REPORT
            // ============================================================
            // Utilizziamo le 4 colonne (Cliente, Quantità, Importo, Provvigione)
            ExcelHelper.SetTitolo(ws, titolo, 1, 4);

            // ============================================================
            // 2) HEADER DELLA TABELLA (Riga 3)
            // ============================================================
            ws.Cell(3, 1).Value = "Cliente";
            ws.Cell(3, 2).Value = "Quantità";
            ws.Cell(3, 3).Value = "Importo";
            ws.Cell(3, 4).Value = "Provvigione";

            ws.Range(3, 1, 3, 4).Style
                .Font.SetBold()
                .Fill.SetBackgroundColor(XLColor.LightGray)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin);

            int row = 4;

            // ============================================================
            // 3) RIGHE DELLA TABELLA
            // ============================================================
            foreach (var r in righe)
            {
                ws.Cell(row, 1).Value = r.NomeCliente;
                ws.Cell(row, 2).Value = r.Quantita;
                ws.Cell(row, 3).Value = r.CommissioniTotali;
                ws.Cell(row, 4).Value = r.ValoreProvvigioneAgente;

                // Applicazione formattazione a 2 decimali su tutte le colonne numeriche
                ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0.00"; // Quantità con decimali
                ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00"; // Importo
                ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00"; // Provvigione

                ws.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);

                row++;
            }

            // ============================================================
            // 4) RIGA TOTALI
            // ============================================================
            ws.Cell(row, 1).Value = "TOTALE";
            ws.Cell(row, 1).Style.Font.SetBold();

            // Formule per i totali dinamici
            ws.Cell(row, 2).FormulaA1 = $"=SUM(B4:B{row - 1})";
            ws.Cell(row, 3).FormulaA1 = $"=SUM(C4:C{row - 1})";
            ws.Cell(row, 4).FormulaA1 = $"=SUM(D4:D{row - 1})";

            ws.Range(row, 1, row, 4).Style
                .Font.SetBold()
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin);

            // Mantenimento della formattazione a 2 decimali anche nei totali
            ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";

            // ============================================================
            // 5) AUTO-FIT E GENERAZIONE STREAM
            // ============================================================
            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            return stream.ToArray();
        }


        // ============================================================================
        //  CREA FILE EXCEL LA STAMPA DEL PROSPETTO 24/05/2026
        //  - Stessa formattazione dei clienti
        //  - Cambia solo la prima colonna (Agente)
        // ============================================================================
        public byte[] CreaExcelProspettoListaOrdini(IEnumerable<object> righe, List<ProspettoColumnConfig> colonne, string nomeMandatario, int mese, int anno)
        {
            // ==== MODIFICA 11/12/2026 ====
            // Titolo in tre celle, intestazioni a capo, totali in fondo alle colonne.

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Dati");

            // ============================================================
            // 1) INTESTAZIONE DOCUMENTO (Informazioni di contesto)
            // ============================================================

            string descrizioneMese = (mese >= 1 && mese <= 12)
                ? CultureInfo.GetCultureInfo("it-IT").DateTimeFormat.GetMonthName(mese).ToUpper()
                : "N/A";

            // TITOLO DINAMICO
            // ==== MODIFICA 11/12/2026 - INIZIO ==== Mandatario, Mese e Anno in tre celle
            var colonneDaEsportare = colonne.Where(x => x.Export).ToList();

            ws.Cell(1, 1).Value = nomeMandatario;
            ws.Cell(1, 2).Value = descrizioneMese;
            ws.Cell(1, 3).Value = anno;

            var intestazione = ws.Range(1, 1, 1, 3);
            intestazione.Style.Font.Bold = true;
            intestazione.Style.Font.FontSize = 16;
            intestazione.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            // ==== MODIFICA 11/12/2026 - FINE ====

            // ============================================================
            // 2) HEADER DELLA TABELLA (Riga 3)
            // ============================================================
            int row = 3;
            int col = 1;

            foreach (var c in colonne.Where(x => x.Export))
            {
                var headerCell = ws.Cell(row, col);
                headerCell.Value = c.Label;

                headerCell.Style.Font.SetBold();
                headerCell.Style.Fill.SetBackgroundColor(XLColor.LightGray);
                headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                // ==== MODIFICA 11/12/2026 - INIZIO ==== Testo a capo
                headerCell.Style.Alignment.WrapText = true;
                headerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                // ==== MODIFICA 11/12/2026 - FINE ====

                col++;
            }

            // ==== MODIFICA 11/12/2026 - INIZIO ====
            ws.Row(row).Height = 48; // circa tre righe di testo, sempre una sola riga di intestazione
            // ==== MODIFICA 11/12/2026 - FINE ====

            row++;

            // ==== MODIFICA 11/12/2026 - INIZIO ====
            int rigaInizioDati = row; // serve per le formule dei totali
            // ==== MODIFICA 11/12/2026 - FINE ====

            // ============================================================
            // 3) INSERIMENTO DATI DINAMICI
            // ============================================================

            //============================================================
            // 3.1 ESTRAZIONE E ORDINAMENTO DEI DATI BASATO SULLA CONFIGURAZIONE JSON
            //    ORDINAMENTO INIZIALE DELLE RIGHE IN BASE ALL'ORDINE DEFINITO NELLE COLONNE (SortOrder + SortDirection)
            // Estraiamo i criteri di ordinamento definiti nel JSON, ordinati per priorità (SortOrder)
            // 27/05/2026
            //============================================================


            // 1. Filtriamo solo le colonne che hanno un valore in 'SortOrder' (richiesto l'ordinamento)
            //    e le ordiniamo in base a quel valore per stabilire la priorità (es. prima 1, poi 2, poi 3).
            var criteriOrdinamento = colonne
                .Where(c => c.SortOrder.HasValue)
                .OrderBy(c => c.SortOrder.Value)
                .ToList();

            // Questa variabile conterrà la sequenza ordinata.
            // Usiamo 'IOrderedEnumerable' perché è l'unico tipo che permette di concatenare gli ordinamenti successivi tramite 'ThenBy'.
            IOrderedEnumerable<object> righeOrdinate = null;

            // Procediamo all'ordinamento solo se ci sono dati da elaborare e se sono stati definiti criteri nel JSON
            if (righe != null && righe.Any() && criteriOrdinamento.Any())
            {
                // -----------------------------------------------------------------------------
                // PRIMO LIVELLO DI ORDINAMENTO (Obbligatorio usare OrderBy / OrderByDescending)
                // -----------------------------------------------------------------------------
                // Recuperiamo il primo criterio (es. SortOrder = 1)
                var primoCriterio = criteriOrdinamento.First();

                // Tramite Reflection, recuperiamo le informazioni della proprietà dell'oggetto usando il nome scritto nel JSON
                var primoProp = righe.First().GetType().GetProperty(primoCriterio.Name);

                // Controlliamo la direzione: se non è espressamente "desc", di default ordiniamo in modo ascendente (A-Z, 0-9)
                bool isAsc = primoCriterio.SortDirection?.ToLower() != "desc";

                // Inizializziamo la sequenza ordinata applicando il primo criterio di sorting
                if (isAsc)
                    righeOrdinate = righe.OrderBy(r => primoProp?.GetValue(r));
                else
                    righeOrdinate = righe.OrderByDescending(r => primoProp?.GetValue(r));

                // -----------------------------------------------------------------------------
                // LIVELLI DI ORDINAMENTO SUCCESSIVI (Obbligatorio usare ThenBy / ThenByDescending)
                // -----------------------------------------------------------------------------
                // Cicliamo a partire dal secondo criterio (indice 1) fino alla fine della lista.
                // Usiamo 'ThenBy' per fare in modo che C# ordini i "duplicati" del primo livello 
                // senza distruggere l'ordinamento appena calcolato.
                for (int i = 1; i < criteriOrdinamento.Count; i++)
                {
                    var criterio = criteriOrdinamento[i];

                    // Recuperiamo la proprietà specifica per questo livello tramite Reflection
                    var prop = righe.First().GetType().GetProperty(criterio.Name);
                    bool isNextAsc = criterio.SortDirection?.ToLower() != "desc";

                    // Concateniamo il nuovo sotto-ordinamento alla struttura 'righeOrdinate' esistente
                    if (isNextAsc)
                        righeOrdinate = righeOrdinate.ThenBy(r => prop?.GetValue(r));
                    else
                        righeOrdinate = righeOrdinate.ThenByDescending(r => prop?.GetValue(r));
                }
            }

            // -----------------------------------------------------------------------------
            // APPLICAZIONE DEL RISULTATO
            // -----------------------------------------------------------------------------
            // Se 'righeOrdinate' è stato popolato (quindi c'erano criteri), usiamo la lista ordinata.
            // Se è rimasto 'null' (nessun criterio definito nel JSON), usiamo la lista originale 'righe' così com'è.
            var listaFinale = righeOrdinate ?? righe;

            foreach (var r in listaFinale)
            {
                col = 1;

                foreach (var c in colonne.Where(x => x.Export))
                {
                    var prop = r.GetType().GetProperty(c.Name);
                    var value = prop?.GetValue(r);
                    var cell = ws.Cell(row, col);

                    string fmt = c.Format?.ToLower();

                    // ============================================================
                    // 🔥 GESTIONE FORMATO TESTO (BLOCCA CONVERSIONI EXCEL)
                    // ============================================================
                    // Se la colonna è TEXT → Excel deve trattarla come testo puro.
                    // - Impostiamo il valore come stringa
                    // - Impostiamo il formato "@"
                    // - Allineamento a sinistra
                    // - NON tentiamo conversioni numeriche
                    if (fmt == "text")
                    {
                        cell.Value = value?.ToString();
                        cell.Style.NumberFormat.Format = "@"; // ← BLOCCA conversioni automatiche
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                        col++;
                        continue; // ← evita che il resto del codice tocchi la cella
                    }


                    // ==== MODIFICA 01/11/2026 - INIZIO ====
                    // Flag 0/1 (es. Fatturata, colonna int) con format "boolean" nel JSON: esporta SI / NO,
                    // come già avviene per i veri bool (InRitardo, DaFatturare).
                    // Con valore null non entra qui: resta la cella vuota gestita più sotto.
                    if (fmt == "boolean" && value is int flag)
                    {
                        cell.Value = flag == 1 ? "SI" : "NO";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        col++;
                        continue;   // stesso schema del ramo "text": evita che il resto del codice tocchi la cella
                    }
                    // ==== MODIFICA 01/11/2026 - FINE ====


                    // ============================================================
                    // 29/09/2026 GESTIONE TIPI DI DATO PER CLOSEDXML (solo se NON è testo)
                    // ============================================================

                    if (value == null)
                    {
                        cell.Value = Blank.Value;
                    }
                    else if (value is bool boolValue)
                    {
                        // CONVERTE TRUE/FALSE IN SI/NO
                        cell.Value = boolValue ? "SI" : "NO";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                    else if (value is int intValue)
                    {
                        // Gestione numeri interi (es. GiorniRitardo)
                        cell.Value = intValue;
                    }
                    //else if (value is DateTime dt)
                    //{
                    //    cell.Value = dt;
                    //}
                    //else if (decimal.TryParse(value.ToString(), out decimal decimalValue))
                    //{
                    //    cell.Value = decimalValue;
                    //}
                    //15/12/2026
                    else if (value is DateTime dt)
                    {
                        if (dt < DataMinimaExcel)
                        {
                            ////15/12/2026 Data non rappresentabile in Excel (tipico errore: anno digitato a 2 cifre, 0026 invece di 2026).
                            // La scrivo come testo in rosso: l'export non si blocca e l'errore resta visibile nel file.
                            cell.Value = dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                            cell.Style.NumberFormat.Format = "@";
                            cell.Style.Font.SetFontColor(XLColor.Red);
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                            col++;
                            continue; // salta il formattatore dinamico sotto, che imposterebbe un formato data su una cella di testo
                        }

                        cell.Value = dt;
                    }
                    //17/12/2026 Inizio
                    // Tipi numerici nativi: nessun passaggio da stringa, quindi nessuna dipendenza
                    // dalla cultura del server (punto o virgola come separatore decimale).
                    else if (value is decimal or double or float or long or short or byte)
                    {
                        cell.Value = Convert.ToDouble(value);
                    }
                    // Valori arrivati come stringa ma numerici: stesso comportamento di prima del 15/12.
                    // Le colonne con format "text" non arrivano qui (escono prima con continue).
                    else if (decimal.TryParse(value.ToString(), out decimal valoreNumerico))
                    {
                        cell.Value = valoreNumerico;
                    }
                    else
                    {
                        cell.Value = value.ToString();
                    }
                    //17/12/2026 FINE
                    // ============================================================
                    //  FORMATTATORE DINAMICO BASATO SUL JSON
                    // ============================================================
                    if (!string.IsNullOrEmpty(fmt))
                    {
                        if (fmt == "int")
                        {
                            cell.Style.NumberFormat.Format = "#,##0";
                        }
                        // 18/12/2026 i decimali seguono il suffisso del JSON: "decimal:0.000" -> 3 cifre.
                        // Senza suffisso restano 2 cifre, come prima.
                        else if (fmt.Contains("decimal"))
                        {
                            int cifre = 2;
                            var parti = fmt.Split(':');                 // fmt è già in minuscolo
                            if (parti.Length > 1)
                            {
                                var dec = parti[1].Split('.');
                                if (dec.Length > 1) cifre = dec[1].Length;   // zeri dopo il punto
                            }
                            cell.Style.NumberFormat.Format = cifre > 0 ? "#,##0." + new string('0', cifre) : "#,##0";
                        }
                        // Gestione specifica formato valuta con simbolo Euro
                        else if (fmt.Contains("currency"))
                        {
                            cell.Style.NumberFormat.Format = "€ #,##0.00";
                        }
                        else if (fmt.Contains("percent"))
                        {
                            // Excel vuole il valore matematico (0,05), ma tu salvi 5.
                            // Quindi lo convertiamo automaticamente.
                            if (decimal.TryParse(value?.ToString(), out decimal perc))
                                cell.Value = perc / 100m;

                            cell.Style.NumberFormat.Format = "0.00%";
                        }
                        else if (fmt.Contains("date"))
                        {
                            // Recupero formato data specifico se presente, altrimenti default
                            cell.Style.DateFormat.Format = fmt.Contains(":") ? fmt.Split(':')[1] : "dd/MM/yyyy";
                        }
                    }

                    col++;
                }

                row++;
            }

            // ==== MODIFICA 11/12/2026 - INIZIO ==== Totali in fondo alle colonne
            int ultimaRigaDati = row - 1;

            if (ultimaRigaDati >= rigaInizioDati) // senza righe non c'è nulla da sommare
            {
                for (int i = 0; i < colonneDaEsportare.Count; i++)
                {
                    if (!colonneDaEsportare[i].Totalizza)
                        continue;

                    int numeroColonna = i + 1;

                    ws.Cell(row, numeroColonna).Value = "TOTALE";

                    var datiColonna = ws.Range(rigaInizioDati, numeroColonna, ultimaRigaDati, numeroColonna);
                    var cellaSomma = ws.Cell(row + 1, numeroColonna);
                    cellaSomma.FormulaA1 = $"SUM({datiColonna.RangeAddress})";
                    // stesso formato dei dati (numero o euro)
                    cellaSomma.Style.NumberFormat.Format = ws.Cell(rigaInizioDati, numeroColonna).Style.NumberFormat.Format;

                    var bloccoTotale = ws.Range(row, numeroColonna, row + 1, numeroColonna);
                    bloccoTotale.Style.Font.Bold = true;
                    bloccoTotale.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    bloccoTotale.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                    bloccoTotale.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }
            }
            // ==== MODIFICA 11/12/2026 - FINE ====

            // ============================================================
            // 4) FINALIZZAZIONE FILE
            // ============================================================
            // Auto-dimensionamento delle colonne in base al contenuto generato
            // ==== MODIFICA 11/12/2026 - INIZIO ====
            // La larghezza si calcola dai dati in giù, così le intestazioni lunghe vanno a capo
            int ultimaRiga = Math.Max(rigaInizioDati, row + 1);

            for (int numeroColonna = 1; numeroColonna <= Math.Max(3, colonneDaEsportare.Count); numeroColonna++)
            {
                var colonnaExcel = ws.Column(numeroColonna);
                colonnaExcel.AdjustToContents(rigaInizioDati, ultimaRiga);

                // spazio minimo; le prime tre devono contenere anche il titolo
                double larghezzaTitolo = numeroColonna <= 3 ? ws.Cell(1, numeroColonna).GetString().Length * 1.5 : 0;
                colonnaExcel.Width = Math.Max(colonnaExcel.Width, Math.Max(15, larghezzaTitolo));
            }
            // ==== MODIFICA 11/12/2026 - FINE ====

            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            return stream.ToArray();
        }

        // --- REPORT 1: DETTAGLIO ANNUALE PER FATTURE CLIENTE ---
        /// <summary>
        /// Genera un file Excel multi-colonna rappresentante il prospetto annuale delle fatture.
        /// Organizza i dati in blocchi mensili da 4 colonne (Nr. Fatt, Cliente, Kg, Importo) 
        /// con formattazione numerica rigorosa e stili visivi conformi al layout aziendale.
        /// </summary>
        /// <summary>
        /// Genera il prospetto annuale delle fatture in formato Excel.
        /// Il report organizza i dati in blocchi mensili da 4 colonne con formattazione numerica specifica,
        /// separatori tratteggiati per le righe di dettaglio e bordi esterni spessi per i totali a fondo pagina.
        /// </summary>
        public byte[] GeneraExcelRiepilogoFatture(int anno, string mandatario, string connectionString, int idMandatario)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Prospetto Annuale Fatture");

            // Mapping dei nomi dei mesi per le testate e dei prefissi per il recupero dati dal database
            string[] mesiEstesi = { "GENNAIO", "FEBBRAIO", "MARZO", "APRILE", "MAGGIO", "GIUGNO", "LUGLIO", "AGOSTO", "SETTEMBRE", "OTTOBRE", "NOVEMBRE", "DICEMBRE" };
            string[] prefissi = { "Gen", "Feb", "Mar", "Apr", "Mag", "Giu", "Lug", "Ago", "Set", "Ott", "Nov", "Dic" };

            // --- FASE 1: DEFINIZIONE STRUTTURA E STILE DELLE INTESTAZIONI ---
            for (int i = 0; i < 12; i++)
            {
                int c = (i * 4) + 1; // Calcolo offset colonna per ogni mese

                // Formattazione riga mese (Cella unita con bordo spesso)
                var monthRange = ws.Range(1, c, 1, c + 3);
                monthRange.Merge().Value = mesiEstesi[i];
                monthRange.Style.Font.SetBold().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                monthRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thick);

                // Definizione label colonne di dettaglio
                ws.Cell(2, c).Value = "Nr. Fatt";
                ws.Cell(2, c + 1).Value = "Cliente";
                ws.Cell(2, c + 2).Value = "Kg.";
                ws.Cell(2, c + 3).Value = "Importo";

                // Styling testata colonne (Allineamento centrato e bordo perimetrale spesso)
                var headerRange = ws.Range(2, c, 2, c + 3);
                headerRange.Style.Font.SetBold().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                headerRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thick);
            }

            // --- FASE 2: ELABORAZIONE DATI E POPOLAMENTO GRIGLIA ---
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                SqlCommand cmd = new SqlCommand("spGeneraProspettoAnnualeExcel_Fatture", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Anno", SqlDbType.Int).Value = anno;
                cmd.Parameters.Add("@IdMandatario", SqlDbType.Int).Value = idMandatario;

                conn.Open();

                int rigaInizioDati = 3;
                int rigaMassimaRaggiunta = 3;

                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    int rigaCorrente = rigaInizioDati;
                    while (rdr.Read())
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            int col = (i * 4) + 1;
                            string p = prefissi[i];
                            var clienteVal = rdr[$"{p}_Cliente"]?.ToString();

                            // Inserimento dati solo in presenza di record validi per il mese corrente
                            if (!string.IsNullOrEmpty(clienteVal))
                            {
                                // Nr. Fattura: Formato numerico intero allineato a destra
                                var cellFatt = ws.Cell(rigaCorrente, col);
                                cellFatt.Value = rdr[$"{p}_NrFatt"] == DBNull.Value ? 0 : Convert.ToInt32(rdr[$"{p}_NrFatt"]);
                                cellFatt.Style.NumberFormat.Format = "0";
                                cellFatt.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

                                // Ragione Sociale Cliente
                                ws.Cell(rigaCorrente, col + 1).Value = clienteVal;

                                // Quantità KG: Formato decimale (2 cifre) con separatore migliaia e bordo tratteggiato
                                var cellKg = ws.Cell(rigaCorrente, col + 2);
                                cellKg.Value = rdr[$"{p}_Kg"] == DBNull.Value ? 0 : Convert.ToDouble(rdr[$"{p}_Kg"]);
                                cellKg.Style.NumberFormat.Format = "#,##0.00";
                                cellKg.Style.Border.SetLeftBorder(XLBorderStyleValues.Dotted);

                                // Importo Valuta: Formato Euro con bordo tratteggiato a sinistra
                                var cellImp = ws.Cell(rigaCorrente, col + 3);
                                cellImp.Value = rdr[$"{p}_Importo"] == DBNull.Value ? 0 : Convert.ToDouble(rdr[$"{p}_Importo"]);
                                cellImp.Style.NumberFormat.Format = "#,##0.00\" €\"";
                                cellImp.Style.Border.SetLeftBorder(XLBorderStyleValues.Dotted);
                            }
                        }
                        rigaCorrente++;
                        rigaMassimaRaggiunta = rigaCorrente;
                    }
                }

                // --- FASE 3: CALCOLO TOTALI E APPLICAZIONE BORDATURE FINALI ---
                // Si imposta il totale con una riga di distacco rispetto all'ultimo record inserito
                int rigaTotale = rigaMassimaRaggiunta + 1;

                for (int i = 0; i < 12; i++)
                {
                    int col = (i * 4) + 1;

                    // Bordo perimetrale spesso per l'intero blocco dati del mese
                    ws.Range(1, col, rigaMassimaRaggiunta, col + 3).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thick);

                    // Totale KG: Inserimento formula SUM e bordatura Thick completa (Outside)
                    var cellTotKg = ws.Cell(rigaTotale, col + 2);
                    cellTotKg.FormulaA1 = $"SUM({ws.Cell(rigaInizioDati, col + 2).Address}:{ws.Cell(rigaMassimaRaggiunta - 1, col + 2).Address})";
                    cellTotKg.Style.Font.SetBold().NumberFormat.Format = "#,##0.00";
                    cellTotKg.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                    cellTotKg.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thick);

                    // Totale Importo: Inserimento formula SUM e bordatura Thick completa (Outside)
                    var cellTotImp = ws.Cell(rigaTotale, col + 3);
                    cellTotImp.FormulaA1 = $"SUM({ws.Cell(rigaInizioDati, col + 3).Address}:{ws.Cell(rigaMassimaRaggiunta - 1, col + 3).Address})";
                    cellTotImp.Style.Font.SetBold().NumberFormat.Format = "#,##0.00\" €\"";
                    cellTotImp.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                    cellTotImp.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thick);
                }
            }

            // Ottimizzazione automatica della larghezza delle colonne
            ws.Columns().AdjustToContents();

            // Restituzione del file tramite finalizzazione dello stream (metodo helper)
            return Finalizza(wb);
        }


        // --- REPORT 2: DETTAGLIO ANNUALE PER CLIENTE ---
        /// <summary>
        /// Genera il prospetto annuale clienti con riga dei totali evidenziata in verde,
        /// incluse le colonne percentuali, e ottimizzazione della visibilità dei mesi.
        /// </summary>
        /// <summary>
        /// Genera un file Excel contenente il prospetto annuale dei clienti.
        /// Include KG e Euro per ogni mese, totali annuali e incidenza percentuale.
        /// </summary>
        /// <param name="anno">Anno di riferimento per il report.</param>
        /// <param name="mandatario">Nome del mandatario (opzionale per intestazioni).</param>
        /// <param name="connectionString">Stringa di connessione al database SQL Server.</param>
        /// <param name="idMandatario">ID univoco del mandatario per il filtro dati.</param>
        /// <returns>Array di byte rappresentante il file Excel generato.</returns>
        public byte[] GeneraExcelRiepilogoClienti(int anno, string mandatario, string connectionString, int idMandatario)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Prospetto Annuale Clienti");

            // Array per la gestione dinamica delle colonne mensili
            string[] mesiEstesi = {
        "Gennaio", "Febbraio", "Marzo", "Aprile", "Maggio", "Giugno",
        "Luglio", "Agosto", "Settembre", "Ottobre", "Novembre", "Dicembre"
    };

            // Definizione dei colori istituzionali per il report
            var coloreVerdeTotali = XLColor.FromHtml("#92D050");
            var coloreBluHeader = XLColor.LightSteelBlue;
            var coloreGrigioHeader = XLColor.LightGray;

            // --- 1. DEFINIZIONE STRUTTURA INTESTAZIONI (HEADER) ---

            // Colonna "CLIENTE" (Unione di due righe verticali)
            ws.Cell(1, 1).Value = "CLIENTE";
            ws.Range(1, 1, 2, 1).Merge().Style
                .Font.SetBold()
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(coloreGrigioHeader)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin);

            // Generazione dinamica delle colonne per i 12 mesi
            for (int i = 0; i < 12; i++)
            {
                // Ogni mese occupa 2 colonne (Kg e Euro), partendo dalla colonna 2
                int colBase = 2 + (i * 2);

                // Header Mese (Sopra KG ed Euro)
                var rangeMese = ws.Range(1, colBase, 1, colBase + 1);
                rangeMese.Merge().Value = mesiEstesi[i].ToUpper();
                rangeMese.Style
                    .Font.SetBold()
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                    .Fill.SetBackgroundColor(coloreGrigioHeader)
                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin);

                // Sub-Header: KG e Euro
                ws.Cell(2, colBase).Value = "Kg";
                ws.Cell(2, colBase + 1).Value = "Euro";
                ws.Range(2, colBase, 2, colBase + 1).Style
                    .Font.SetBold()
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            }

            // Header Sezione Totali Annuali
            int colTotAnnuale = 2 + (12 * 2);
            var rangeTitoloAnnuale = ws.Range(1, colTotAnnuale, 1, colTotAnnuale + 1);
            rangeTitoloAnnuale.Merge().Value = "ANNUALE";
            rangeTitoloAnnuale.Style
                .Font.SetBold()
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(coloreBluHeader)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thick);

            ws.Cell(2, colTotAnnuale).Value = "KG";
            ws.Cell(2, colTotAnnuale + 1).Value = "Euro";
            ws.Range(2, colTotAnnuale, 2, colTotAnnuale + 1).Style.Font.SetBold().Border.SetOutsideBorder(XLBorderStyleValues.Thin);

            // Header Sezione Incidenza Percentuale
            int colPerc = colTotAnnuale + 2;
            var rangeTitoloPerc = ws.Range(1, colPerc, 1, colPerc + 1);
            rangeTitoloPerc.Merge().Value = "ANNUALE %";
            rangeTitoloPerc.Style
                .Font.SetBold()
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(coloreBluHeader)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thick);

            ws.Cell(2, colPerc).Value = "Kg %";
            ws.Cell(2, colPerc + 1).Value = "Euro %";
            ws.Range(2, colPerc, 2, colPerc + 1).Style.Font.SetBold().Border.SetOutsideBorder(XLBorderStyleValues.Thin);

            // --- 2. RECUPERO DATI E POPOLAMENTO RIGHE ---

            int rigaInizioDati = 3;
            int rigaCorrente = rigaInizioDati;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                //SqlCommand cmd = new SqlCommand("spGeneraProspettoAnnualeExcel_Cliente", conn);//SOLO CLIENTE CHE HANNO UNA RIGA IN PROSPETTO
                SqlCommand cmd = new SqlCommand("[spGeneraProspettoAnnualeExcel_Cliente_Completo]", conn);//TUTTI I CLIENTI ANCHE QUELLI CHE NON HANNO RIGHE IN PROSPETTO
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Anno", SqlDbType.Int).Value = anno;
                cmd.Parameters.Add("@IdMandatario", SqlDbType.Int).Value = idMandatario;

                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        // Scrittura Ragione Sociale Cliente
                        ws.Cell(rigaCorrente, 1).Value = rdr["Cliente"]?.ToString();

                        // Ciclo popolamento valori mensili
                        for (int i = 0; i < 12; i++)
                        {
                            int colBase = 2 + (i * 2);
                            string nomeMese = mesiEstesi[i];

                            ws.Cell(rigaCorrente, colBase).Value = Convert.ToDouble(rdr[$"{nomeMese}_Kg"] == DBNull.Value ? 0 : rdr[$"{nomeMese}_Kg"]);
                            ws.Cell(rigaCorrente, colBase + 1).Value = Convert.ToDouble(rdr[$"{nomeMese}_Euro"] == DBNull.Value ? 0 : rdr[$"{nomeMese}_Euro"]);

                            // Formattazione numerica standard
                            ws.Range(rigaCorrente, colBase, rigaCorrente, colBase + 1).Style.NumberFormat.Format = "#,##0.00";
                        }

                        // Scrittura Totali Annuali recuperati da DB
                        ws.Cell(rigaCorrente, colTotAnnuale).Value = Convert.ToDouble(rdr["Totale_Annuale_Kg"] == DBNull.Value ? 0 : rdr["Totale_Annuale_Kg"]);
                        ws.Cell(rigaCorrente, colTotAnnuale + 1).Value = Convert.ToDouble(rdr["Totale_Annuale_Euro"] == DBNull.Value ? 0 : rdr["Totale_Annuale_Euro"]);
                        ws.Range(rigaCorrente, colTotAnnuale, rigaCorrente, colTotAnnuale + 1).Style.NumberFormat.Format = "#,##0.00";

                        rigaCorrente++;
                    }
                }
            }

            // --- 3. GESTIONE RIGA TOTALI E FORMULE EXCEL ---

            int rigaTotaleFisico = rigaCorrente;

            // Calcolo Somme Verticali (Mesi e Totale Annuale)
            for (int c = 2; c <= colTotAnnuale + 1; c++)
            {
                var cellaTotale = ws.Cell(rigaTotaleFisico, c);
                string letteraColonna = ws.Cell(rigaInizioDati, c).WorksheetColumn().ColumnLetter();

                // Inserimento formula SUM dinamica
                cellaTotale.FormulaA1 = $"SUM({letteraColonna}{rigaInizioDati}:{letteraColonna}{rigaTotaleFisico - 1})";

                // Formattazione estetica riga totale (Verde)
                cellaTotale.Style.Font.SetBold().Fill.SetBackgroundColor(coloreVerdeTotali);
                cellaTotale.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thick);
                cellaTotale.Style.NumberFormat.Format = "#,##0.00";
            }

            // Calcolo Formule Percentuali (Incidenza riga su totale generale)
            string refTotaleKg = ws.Cell(rigaTotaleFisico, colTotAnnuale).Address.ToString();
            string refTotaleEuro = ws.Cell(rigaTotaleFisico, colTotAnnuale + 1).Address.ToString();

            for (int r = rigaInizioDati; r <= rigaTotaleFisico; r++)
            {
                string refKgCliente = ws.Cell(r, colTotAnnuale).Address.ToString();
                string refEuroCliente = ws.Cell(r, colTotAnnuale + 1).Address.ToString();

                // Formula % Kg
                var cellaPercKg = ws.Cell(r, colPerc);
                cellaPercKg.FormulaA1 = $"=IF({refTotaleKg}<>0, {refKgCliente}/{refTotaleKg}, 0)";
                cellaPercKg.Style.NumberFormat.Format = "0.00%";

                // Formula % Euro
                var cellaPercEuro = ws.Cell(r, colPerc + 1);
                cellaPercEuro.FormulaA1 = $"=IF({refTotaleEuro}<>0, {refEuroCliente}/{refTotaleEuro}, 0)";
                cellaPercEuro.Style.NumberFormat.Format = "0.00%";

                // Evidenziazione verde anche per le percentuali nella riga finale (100%)
                if (r == rigaTotaleFisico)
                {
                    ws.Range(r, colPerc, r, colPerc + 1).Style
                        .Font.SetBold()
                        .Fill.SetBackgroundColor(coloreVerdeTotali)
                        .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                }
            }

            // --- 4. RIFINITURE LAYOUT E VISIBILITÀ ---

            // Adattamento automatico del contenuto
            ws.Columns().AdjustToContents();

            // Incremento manuale della larghezza per garantire la leggibilità dei mesi
            for (int c = 2; c <= colPerc + 1; c++)
            {
                ws.Column(c).Width += 3; // Padding di sicurezza
            }

            // --- CORREZIONE ERRORE CS1061: APPLICAZIONE BORDI SEPARATORI ---

            // Sezione ANNUALE (Col Tot Ann e Col Tot Ann + 1)
            var rangeAnnuale = ws.Range(1, colTotAnnuale, rigaTotaleFisico, colTotAnnuale + 1);
            rangeAnnuale.Style.Border.LeftBorder = XLBorderStyleValues.Thick;
            rangeAnnuale.Style.Border.RightBorder = XLBorderStyleValues.Thick;

            // Sezione PERCENTUALI (Col Perc e Col Perc + 1)
            var rangePercentuali = ws.Range(1, colPerc, rigaTotaleFisico, colPerc + 1);
            rangePercentuali.Style.Border.RightBorder = XLBorderStyleValues.Thick;

            // Esportazione finale del workbook
            return Finalizza(wb);
        }


        private byte[] Finalizza(XLWorkbook wb)
        {
            foreach (var w in wb.Worksheets)
            {
                w.Columns().AdjustToContents();
                // Formattazione aggiuntiva mia: rendiamo gli header grassetto
                w.Row(1).Style.Font.SetBold();
                w.Row(2).Style.Font.SetBold();
            }

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

    }
}
