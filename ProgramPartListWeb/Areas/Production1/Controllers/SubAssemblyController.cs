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

      
        public SubAssemblyController(ISubassemblyRepository manu) => _manu = manu;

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
            try
            {
                bool result = false;
                Debug.WriteLine($@"ID : {prod.RecordId}");
                if (prod.RecordId > 0)
                {
                    Debug.WriteLine($@"EDIT");
                    result = await _manu.EditP1SAGroupPerformanceList(prod, section);
                }
                else
                {
                    Debug.WriteLine($@"INSERT");
                    result = await _manu.AddP1SAGroupPerformanceList(prod, section);
                }

                if (!result) return JsonPostError("Update INSERT failed.", 500);
                return JsonCreated(result, "Group data update successfully");
            }
            catch (Exception ex)
            {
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