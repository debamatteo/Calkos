using System.Collections.Generic;

namespace Calkos.web.Models.Prospetti
{
    /// <summary>
    /// Rappresenta la configurazione di una singola colonna di un prospetto.
    /// I dati arrivano dal file JSON (es. cobral.json).
    /// </summary>
    public class ProspettoColumnConfig
    {
        /// <summary>
        /// Nome della proprietà nel modello (es. "NumeroFattura", "Quantita").
        /// Deve corrispondere al nome della proprietà C# (RigaCobral, ecc.).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Etichetta da mostrare in tabella, Excel, PDF.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Indica se la colonna è visibile oppure no.
        /// </summary>
        public bool Visible { get; set; }

        /// <summary>
        /// Formato logico del valore (es. "text", "int", "currency", "date:dd/MM/yyyy", "decimal:0.00").
        /// Sarà usato da Excel e PDF per formattare correttamente.
        /// </summary>
        public string Format { get; set; } = "text";

        /// <summary>
        /// Larghezza relativa della colonna (usata soprattutto per PDF).
        /// </summary>
        public int Width { get; set; } = 1;

        public bool Export { get; set; } = true;// determina se esportare una colonna del prospetto nel file pdf\excel

        // 🔥 NUOVE PROPRIETÀ PER L'ORDINAMENTO 27/05/2026
        public int? SortOrder { get; set; }       // 1 per il primo campo, 2 per il secondo, ecc.
        public string SortDirection { get; set; } // "asc" oppure "desc"

        /// <summary>
        /// NUOVO 07/08/2026: indica se questa colonna è visibile/esportabile per il ruolo Agente. Default true: le colonne esistenti restano
        /// visibili all'Agente finché non le marchiamo esplicitamente false nel json del singolo mandatario.
        /// </summary>
        public bool VisibileAgente { get; set; } = true;

        // ==== MODIFICA 11/12/2026 - INIZIO ==== Totali nell'export Excel
        /// <summary>
        /// Se true, l'export Excel scrive il totale in fondo alla colonna.
        /// Default false: le colonne senza "totalizza" nel json non vengono sommate.
        /// </summary>
        public bool Totalizza { get; set; }
        // ==== MODIFICA 11/12/2026 - FINE ====
    }

    /// <summary>
    /// Rappresenta la configurazione completa di un prospetto (insieme di colonne).
    /// </summary>
    public class ProspettoConfig
    {
        /// <summary>
        /// Elenco delle colonne configurate per il prospetto.
        /// </summary>
        public List<ProspettoColumnConfig> Columns { get; set; } = new();
    }
}