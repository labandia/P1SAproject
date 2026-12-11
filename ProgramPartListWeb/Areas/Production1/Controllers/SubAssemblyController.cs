using DocumentFormat.OpenXml.Bibliography;
using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Controllers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace ProgramPartListWeb.Areas.Production1.Controllers
{
    public class SubAssemblyController : ExtendController
    {
        private readonly ISubassemblyRepository _manu;
        private readonly IProductionDailyOutputRepository _prod;


        public SubAssemblyController(ISubassemblyRepository manu, IProductionDailyOutputRepository prod) {
            _manu = manu;
            _prod = prod;
        }

        //======================================================
        //============== ENCODE PAGE DATA  ===========
        //====================================================
        [HttpGet]
        public async Task<ActionResult> GetGroupDashboardData(int month, int year)
        {
            var res = await _manu.GetScheduleTarget(month, year);
            if (res == null)
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }


        //======================================================
        //============== GROUP DASHBOARD DATA  ===========
        //====================================================
        [HttpGet]
        public async Task<ActionResult> GetGroupDashboardData(int section)
        {
            Debug.WriteLine("Group Dashboard ID : " + section);

            var res = await _manu.GetP1SAGroupDataSummary(section);
            if (res == null)
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }
        [HttpGet]
        public async Task<ActionResult> GetGroupListData(int section)
        {
            Debug.WriteLine("Group Section ID : " + section);

            switch (section)
            {
                case 1:
                    {
                        var res = await _manu.GetP1SAGroupProcessData<ProductionP1_MoldingModel>(section);

                        if (res == null || !res.Any())
                            return JsonNotFound("No Active Lines found");

                        return JsonSuccess(res);
                    }

                case 2:
                    {
                        var res = await _manu.GetP1SAGroupProcessData<ProductionP1_PressModel>(section);

                        if (res == null || !res.Any())
                            return JsonNotFound("No Active Lines found");

                        return JsonSuccess(res);
                    }

                default:
                    return JsonNotFound("Invalid section");
            }

        }

        [HttpGet]
        public async Task<ActionResult> GetManageGroupDataList(string month, int section)
        {
            switch (section)
            {
                case 1:
                    {
                        var res = await _manu.GetP1SAGroupDataList<ProductionP1_MoldingModel>(month, 1);

                        if (res == null || !res.Any())
                            return JsonNotFound("No Active Lines found");

                        return JsonSuccess(res);
                    }
                case 2:
                    {
                        var res = await _manu.GetP1SAGroupDataList<ProductionP1_PressModel>(month, 2);

                        if (res == null || !res.Any())
                            return JsonNotFound("No Active Lines found");

                        return JsonSuccess(res);
                    }

                default:
                    return JsonNotFound("Invalid section");
            }


        }


        [HttpPost]
        public async Task<ActionResult> AddGroupDataPerformance(ProductionGroupModel prod, int section)
        {
            Debug.WriteLine($@"Section: {section}");    

            try
            {
                object passobj;

                DateTime groupDate;

                if (!DateTime.TryParse(prod.GroupDate, out groupDate))
                    return JsonPostError("Invalid GroupDate.", 400);

                switch (section)
                {
                    case 1:
                        passobj = new ProductionP1_MoldingModel
                        {
                            RecordId = prod.RecordId,
                            GroupDate = groupDate,
                            MoldFrame = prod.Group1,
                            MoldImpeller = prod.Group2,
                            MoldInsulator = prod.Group3,
                            TargetOutput = prod.TargetOutput
                        };
                        break;

                    case 2:
                        passobj = new ProductionP1_PressModel
                        {
                            RecordId = prod.RecordId,
                            GroupDate = groupDate,
                            RotorCover = prod.Group1,
                            Aluminum = prod.Group2,
                            Stator = prod.Group3,
                            ServoMotor = prod.OP,
                            TargetOutput = prod.TargetOutput
                        };
                        break;

                    default:
                        return JsonPostError("Invalid section.", 400);
                }

                Debug.WriteLine($"ID: {prod.RecordId}");
                Debug.WriteLine($"Section: {section}");

                bool result;

                if (prod.RecordId > 0)
                {
                    Debug.WriteLine("EDIT");

                    result = await _manu.EditP1SAGroupPerformanceList(
                        passobj, section);
                }
                else
                {
                    Debug.WriteLine("INSERT");

                    result = await _manu.AddP1SAGroupPerformanceList(
                        passobj, section);
                }

                if (!result)
                    return JsonPostError("Group data INSERT/UPDATE failed.", 500);

                return JsonCreated(result, "Group data updated successfully");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);

                return JsonError(ex.Message, 500);
            }
        }
        [HttpPost]
        public async Task<ActionResult> DeleteGroupDataPerformance(int reordID, int section)
        {
            try
            {
                bool result = await _manu.DeleteP1SAGroupList(reordID, section);
                if (!result) return JsonPostError("Insert failed.", 500);
                return JsonCreated(result, "Delete Registration Successfully");
            }
            catch (Exception ex)
            {
                return JsonError(ex.Message, 500);
            }
        }






        [HttpGet]
        public async Task<ActionResult> GetDailyOutputData(int year, int month)
        {
            try
            {
                if (year < 2000 || month < 1 || month > 12)
                    return Json(new
                    {
                        success = false,
                        message = "Invalid year or month."
                    }, JsonRequestBehavior.AllowGet);

                // Fetch daily production records
                var records = await _prod.GetByMonthAsync(year, month);

                // Fetch monthly targets and opening inventory
                var required = await _prod.GetRequiredByMonthAsync(year, month);

                return Json(new
                {
                    success = true,
                    records = records ?? new List<ProductionDailyOutput>(),
                    required = required
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> UpdateDailyOutputCell(
       ProductionDailyOutputCellUpdate model)
        {
            try
            {
                Response.TrySkipIisCustomErrors = true;

                Debug.WriteLine($@"DateInput : {model.ProductionDate} -  column : {model.Column} - value :{model.Value}");


                if (model == null)
                    return Json(new { success = false, message = "Invalid request." });

                if (model.ProductionDate == default(DateTime))
                {
                    Response.StatusCode = 400;
                    return Json(new { success = false, message = "Invalid production date." });
                }

                // Map JavaScript column keys to actual SQL column names.
                var columnMap = new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase)
                {
                    { "plan", "PlanQty" },
                    { "faOutput", "FAOutput" },
                    { "rotorImpAssy", "RotorImpAssy" },
                    { "impeller", "Impeller" },
                    { "smt", "SMT" },
                    { "pcb", "PCB" },
                    { "winding", "Winding" },
                    { "soldering", "Soldering" },
                    { "moldFrame", "MoldFrame" },
                    { "moldImpeller", "MoldImpeller" },
                    { "moldinsulator", "Moldinsulator" },
                    { "aluminumFrame", "AluminumFrame" }
                };

                if (string.IsNullOrWhiteSpace(model.Column) ||
                    !columnMap.TryGetValue(model.Column, out string dbColumn))
                {
                    Response.StatusCode = 400;
                    return Json(new
                    {
                        success = false,
                        message = "Invalid column: " + model.Column
                    });
                }

                if (model.Value < 0)
                {
                    Response.StatusCode = 400;
                    return Json(new
                    {
                        success = false,
                        message = "Negative values are not allowed."
                    });
                }

                bool result = await _prod.UpdateCellAsync(
                    model.ProductionDate.Date,
                    dbColumn,
                    model.Value
                );

                if (!result)
                {
                    Response.StatusCode = 500;
                    return Json(new
                    {
                        success = false,
                        message = "Unable to save production record."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "Record saved successfully."
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine("UPDATE DAILY OUTPUT ERROR:");
                Debug.WriteLine(ex.ToString());

                Response.TrySkipIisCustomErrors = true;
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = "Failed to save production record."
                });
            }
        }



      


        public ActionResult DailyOutput()
        {
            return View();
        }
        
        
        // GET: Production1/EncodeData/1
        public ActionResult EncodeData(int? id)
        {
            int section = id ?? 1;

            ViewBag.Section = section;

            return View();
        }


        // GET: Production1/index/1
        public ActionResult Index(int? id)
        {
            int section = id ?? 1;

            ViewBag.Section = section;

            return View();
        }


        public ActionResult MonitorDashboard(string section)
        {
            ViewBag.Section = section;
            return View();
        }



        // GET: /Molding?year=2026&month=12
        public async Task<ActionResult> ProductionDailyDashboard(int? year, int? month)
        {

            Debug.WriteLine("HERE CALL");
            var now = DateTime.Now;
            int y = year ?? now.Year;
            int m = (month >= 1 && month <= 12) ? month.Value : now.Month;

            var summary = await _prod.GetMonthlySummaryAsync(m, y);
            var log = (await _prod.GetDailyLogAsync(m, y)).ToList();

            var vm = new MoldingDashboardViewModel
            {
                Year = y,
                Month = m,
                DailyLog = log,
                HasData = summary != null
            };

            if (summary != null)
            {
                vm.FrameCard = BuildCard("Mold Frame",
                    summary.DailyTargetMoldFrame, summary.DailyMoldFrame,
                    summary.InventoryMoldFrame, summary.TotalAvailableMoldFrame,
                    summary.AchievementMoldFrame, summary.AverageMoldFrame);

                vm.ImpellerCard = BuildCard("Mold Impeller",
                    summary.DailyTargetMoldImpeller, summary.DailyMoldImpeller,
                    summary.InventoryMoldImpeller, summary.TotalAvailableMoldImpeller,
                    summary.AchievementMoldImpeller, summary.AverageMoldImpeller);

                vm.InsulatorCard = BuildCard("Mold Insulator",
                    summary.DailyTargetMoldInsulator, summary.DailyMoldInsulator,
                    summary.InventoryMoldInsulator, summary.TotalAvailableMoldInsulator,
                    summary.AchievementMoldInsulator, summary.AverageMoldInsulator);
            }

            return Json(vm, JsonRequestBehavior.AllowGet);
        }

        private static MoldingStationCard BuildCard(string name, int? target, int output,
           int inventory, int available, decimal? achievement, decimal? average)
        {
            return new MoldingStationCard
            {
                Name = name,
                DailyTarget = target,
                DailyOutput = output,
                Inventory = inventory,
                TotalAvailable = available,
                Achievement = achievement,
                AveragePerDay = average
            };
        }

        // Returns null unless the day count has a value greater than zero
        private static decimal? CalculateAverage(int total, int? daysRecorded)
        {
            if (!daysRecorded.HasValue || daysRecorded.Value <= 0)
                return null;

            return Math.Round((decimal)total / daysRecorded.Value, 0, MidpointRounding.AwayFromZero);
        }


    }
}