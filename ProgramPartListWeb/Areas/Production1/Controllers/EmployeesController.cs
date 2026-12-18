using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Controllers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace ProgramPartListWeb.Areas.Production1.Controllers
{
    public class EmployeesController : ExtendController
    {
        private readonly IP1EmployeesService _emp;

        public EmployeesController(IP1EmployeesService emp) => _emp = emp;

        // ─────────────────────────────────────────────────────────────────
        // POST: /Production1/Employees/SaveEmployee
        // Saves The Employees Details 
        // ─────────────────────────────────────────────────────────────────
        [HttpPost]
        public async Task<ActionResult> SaveEmployee(EmployeeProfile profile)
        {
            if (profile == null)
                JsonNotFound("No data received.");

            profile.EmployeeCode = (profile.EmployeeCode ?? "").Trim();
            profile.LastName = (profile.LastName ?? "").Trim();
            profile.FirstName = (profile.FirstName ?? "").Trim();
            profile.MiddleName = (profile.MiddleName ?? "").Trim();


            string rest = string.Join(" ", new[] { profile.FirstName, profile.MiddleName }
                                       .Where(s => s.Length > 0));
            profile.FullName = profile.LastName + ", " + rest;

            int result = await _emp.SaveEmployeeManage(profile);

            if (result == 0) return JsonError("Failed to save employee details.");

            return JsonSuccess("Employee details saved successfully.");
        }


        // ─────────────────────────────────────────────────────────────────
        // GET: /Production1/Employees/GetEmployeeList
        // Gets the List of Employee Details
        // ─────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<ActionResult> GetEmployeeList(
                 string search = "",
                 string code = "",
                 int agencyId = 0,       // 0 = all agencies
                 bool? Gender = null,        // null = all genders
                 int DepartmentId = 0,   // 0 = all departments
                 int status = 0,         // 0 = all statuses
                 int displayType = 0)
        {
            //Debug.WriteLine($@"SearchText {search} - 
            //    Code : {code} - Department ID : {DepartmentId} - Status :{status}");

            var res = await _emp.GetEmployeeList(
                search, 
                code, 
                agencyId,
                Gender,
                DepartmentId, 
                status,
                displayType);

            if (res == null || !res.Any())
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }
        // ─────────────────────────────────────────────────────────────────
        // GET: /Production1/Employees/GetEmployeeDetails
        // Gets the List of Employee Details
        // ─────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<ActionResult> GetEmployeeDetails(int employeeId)
        {
            var res = await _emp.GetEmployeeDetails(employeeId);
            if (res == null)
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }

        [HttpGet]
        public async Task<ActionResult> GetEmployeeAttendanceOverview(int employeeId)
        {
            var res = await _emp.GetEmployeeAttendanceOverview(employeeId);
            if (res == null)
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }

        // ─────────────────────────────────────────────────────────────────
        // GET: /Production1/Employees/AddProcessEmployee
        // Gets the Process Data by Department
        // ─────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<ActionResult> GetProcessDepartment(int Department)
        {
            var res = await _emp.LoadProcessData(Department);
            if (res == null || !res.Any())
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }
        // ─────────────────────────────────────────────────────────────────
        // POST: /Production1/Employees/AddProcessEmployee
        // Add New Process Task Job Based on Department 
        // ─────────────────────────────────────────────────────────────────

        [HttpPost]
        public async Task<ActionResult> AddProcessEmployee(ProcessEmployee model)
        {
            int added = await _emp.AddProcessData(model);
            if (added == 0)
                return JsonPostError("Failed to Add a New Process");

            return JsonSuccess(added);
        }



        // ─────────────────────────────────────────────────────────────────
        // GET: /Production1/Employees/GetEmployeeList
        // Gets the List of Employee Details
        // ─────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<ActionResult> GetOverallManpower()
        {
            var res = await _emp.GetEmployeeSummaryReport();
            if (res == null)
                return JsonNotFound("No Active Lines found");
            return JsonSuccess(res);
        }





        // GET: Production1/Employees
        public ActionResult EmployeeList() => View();

        public ActionResult EmployeeDetails(int employeeID) => View();


        // GET: Production1/Employees
        public ActionResult EmployeesForm() => View();

        // GET: Production1/Employees
        public ActionResult Index() => View();

        // GET: Production1/ManpowerOverall
        public ActionResult ManpowerOverall() => View();



        private readonly string imageRoot =
     @"\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\";

        [HttpGet]
        public async Task<ActionResult> EmployeeImage(int employeeId, int departmentId)
        {
            try
            {
                if (employeeId <= 0 || departmentId <= 0)
                    return new HttpStatusCodeResult(400);

                // Get employee image information from database
                var image = await _emp.GetEmployeeImage(employeeId);
                string departmentFolder = pathFolderSection(departmentId);

                if (image == null || string.IsNullOrWhiteSpace(image.ImageFileName))
                    return HttpNotFound();

                // Prevent directory traversal
                string fileName = Path.GetFileName(image.ImageFileName);

                if (string.IsNullOrWhiteSpace(fileName))
                    return HttpNotFound();

                string imagePath = Path.Combine(imageRoot + departmentFolder, fileName);

                Debug.WriteLine($"Employee Image Path: {imagePath}");

                if (!System.IO.File.Exists(imagePath))
                    return HttpNotFound();

                string contentType = GetImageContentType(imagePath);

                return File(imagePath, contentType);
            }
            catch (Exception)
            {
                return new HttpStatusCodeResult(500);
            }
        }

        private string pathFolderSection(int de)
        {
            string path = "";
            switch (de)
            {
                case 1:
                    path = "Molding";
                    break;
                case 2:
                    path = "Press";
                    break;
                case 3:
                    path = "Rotor";
                    break;
                case 4:
                    path = "Winding";
                    break;
                case 5:
                    path = "Circuit";
                    break;
                case 6:
                    path = "Process Control";
                    break;
                case 7:
                    path = "Final";
                    break;
                default:
                    path = "";
                    break;
            }
            return path;
        }

        private string GetImageContentType(string filePath)
        {
            string extension = Path.GetExtension(filePath).ToLowerInvariant();

            switch (extension)
            {
                case ".jpg":
                case ".jpeg":
                    return "image/jpeg";

                case ".png":
                    return "image/png";

                case ".gif":
                    return "image/gif";

                case ".bmp":
                    return "image/bmp";

                case ".webp":
                    return "image/webp";

                default:
                    return "application/octet-stream";
            }
        }
    }
}