using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ProgramPartListWeb.Areas.Production1.Model
{
    public class ProductionDailyOutput
    {
        public int Id { get; set; }

        // Derived on the server from ProductionDate, so it is never edited by the user.
        [Display(Name = "Day")]
        public string DayName { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Production Date")]
        public DateTime ProductionDate { get; set; }

        [Range(0, int.MaxValue)][Display(Name = "Plan Qty")] public int? PlanQty { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "FA Output")] public int? FAOutput { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Rotor Imp. Assy")] public int? RotorImpAssy { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Impeller")] public int? Impeller { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "SMT")] public int? SMT { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "PCB")] public int? PCB { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Winding")] public int? Winding { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Soldering")] public int? Soldering { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Mold Frame")] public int? MoldFrame { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Mold Impeller")] public int? MoldImpeller { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Mold Insulator")] public int? Moldinsulator { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Aluminum Frame")] public int? AluminumFrame { get; set; }

        // Computed by SQL Server (PERSISTED). Read-only: never included in INSERT or UPDATE.
        [Display(Name = "Frame Total")]
        public int? FrameTotalOutput { get; set; }

      
    }


    /// <summary>Maps to dbo.ProductionDailyGroupSection (read-only lookup).</summary>
    public class ProductionDailyGroupSection
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public int SectionID { get; set; }
        public int OrderSet { get; set; }
    }


    public class ProductionDailyOutputCellUpdate
    {
        public DateTime ProductionDate { get; set; }

        public string Column { get; set; }

        public int? Value { get; set; }
    }


}