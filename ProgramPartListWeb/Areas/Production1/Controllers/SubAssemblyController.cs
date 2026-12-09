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
            var rows = await _prod.GetByMonthAsync(year, month);

            // An empty month is valid, so return an empty array with 200 instead of 404.
            var result = (rows ?? Enumerable.Empty<ProductionDailyOutput>())
                .Select(r => new
                {
                    // Send a plain date string. The JS matches on "yyyy-MM-dd".
                    productionDate = r.ProductionDate.ToString("yyyy-MM-dd"),
                    r.PlanQty,
                    r.FAOutput,
                    r.RotorImpAssy,
                    r.Impeller,
                    r.SMT,
                    r.PCB,
                    r.Winding,
                    r.Soldering,
                    r.Moldinsulator,
                    r.MoldFrame,
                    r.AluminumFrame
                })
                .ToList();

            // Plain Json() returns a bare array, which is what the sheet expects.
            // If your JsonSuccess helper wraps the payload, use Json(result, JsonRequestBehavior.AllowGet) here instead.
            return Json(result, JsonRequestBehavior.AllowGet);
        }








        public async Task<ActionResult> DailyOutput()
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
    }
}