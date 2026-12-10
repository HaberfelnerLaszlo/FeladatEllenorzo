using System.ComponentModel.DataAnnotations;

namespace FeladatLibrary.Models
{
    public class FeladatHiany
    {
        [Key]
        public int Id { get; set; }
        public Guid TanuloId { get; set; }
        public required string Osztaly { get; set; }
        public Guid FeladatId { get; set; }
        public string FeladatNev { get; set; } = string.Empty;

        public DateTime Datum { get; set; }
        public bool Hianyzik { get; set; }
    }
}
