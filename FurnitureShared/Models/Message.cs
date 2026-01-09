using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureShared.Models
{
    public class Message
    {
        public int Id { get; set; }

        [Required]
        public string SenderId { get; set; } = null!; // IdentityUser.Id

        public int? ReceiverId { get; set; } // null = message to admin "inbox", otherwise specific user id

        [Required, StringLength(2000)]
        public string Content { get; set; } = null!;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public bool IsFromCustomer { get; set; } // true = from customer, false = from admin

        public bool IsRead { get; set; } = false;
    }
}
