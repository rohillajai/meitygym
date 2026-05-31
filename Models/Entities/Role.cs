using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("roles")]
    public class Role
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(255)]
        [Column("description")]
        public string? Description { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
