using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryMvcApp.Models;

public class Equipment
{
    // 1. Primary Key
    public int Id { get; set; }

    // 2. Unique lab asset code
    [Required(ErrorMessage = "Asset tag is required.")]
    [StringLength(20)]
    [Display(Name = "Asset Tag")]
    public string AssetTag { get; set; } = string.Empty;

    // 3. Equipment name
    [Required(ErrorMessage = "Item name is required.")]
    [StringLength(100)]
    [Display(Name = "Item Name")]
    public string ItemName { get; set; } = string.Empty;

    // 4. Manufacturer / brand
    [Required(ErrorMessage = "Brand is required.")]
    [StringLength(60)]
    public string Brand { get; set; } = string.Empty;

    // 5. Foreign Key to Category (One-to-Many)
    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    // 6. Acquisition cost per unit (PHP)
    [Range(0, 500000, ErrorMessage = "Unit cost must be between 0 and 500,000.")]
    [Column(TypeName = "decimal(18,2)")]
    [DataType(DataType.Currency)]
    [Display(Name = "Unit Cost (PHP)")]
    public decimal UnitCost { get; set; }

    // 7. Total physical units owned
    [Range(1, 500, ErrorMessage = "Total quantity must be between 1 and 500.")]
    [Display(Name = "Total Quantity")]
    public int TotalQuantity { get; set; }

    // 8. Units currently available (auto-deducted / restored)
    [Range(0, 500, ErrorMessage = "Available stock must be between 0 and 500.")]
    [Display(Name = "Available Stock")]
    public int AvailableStock { get; set; }

    // 9. Date purchased / added
    [DataType(DataType.Date)]
    [Display(Name = "Date Acquired")]
    public DateTime DateAcquired { get; set; } = DateTime.Today;

    // 10. Condition flag
    [Display(Name = "Operational")]
    public bool IsOperational { get; set; } = true;

    public List<BorrowRecord> BorrowRecords { get; set; } = new();
}
