using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Controllers;
using Spire.Xls.Core.Spreadsheet.Equation;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
        public async Task<ActionResult> SaveEmployee(EmployeeProfile profile, bool draft = false)
        {
            Debug.WriteLine("==================== SaveEmployee ====================");
            Debug.WriteLine($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            Debug.WriteLine($"Draft: {draft}");

            if (profile == null)
            {
                Debug.WriteLine("Profile is NULL. Model binding failed or empty body.");
                return JsonError("No data received.");
            }

            // ---- Raw input (before normalization) ----
            Debug.WriteLine("---------- RAW INPUT ----------");
            Debug.WriteLine($"EmployeeCode: [{profile.EmployeeCode}]");
            Debug.WriteLine($"LastName: [{profile.LastName}]");
            Debug.WriteLine($"FirstName: [{profile.FirstName}]");
            Debug.WriteLine($"MiddleName: [{profile.MiddleName}]");
            Debug.WriteLine($"Process: [{profile.Process}]");
            Debug.WriteLine($"AgencyId: {profile.AgencyId}");
            Debug.WriteLine($"DepartmentId: {profile.DepartmentId}");
            Debug.WriteLine($"StatusId: {profile.StatusId}");

            if (profile.Information != null)
            {
                var i = profile.Information;
                Debug.WriteLine("---------- INFORMATION ----------");
                Debug.WriteLine($"Gender: {i.Gender}");
                Debug.WriteLine($"Category: {i.Category}");
                Debug.WriteLine($"DateOfBirth: {i.DateOfBirth}");
                Debug.WriteLine($"DateHired: {i.DateHired}");
                Debug.WriteLine($"DateResigned: {i.DateResigned}");
                Debug.WriteLine($"ContactNumber: [{i.ContactNumber}]");
                Debug.WriteLine($"SocialMedia: [{i.SocialMedia}]");
                Debug.WriteLine($"PickUpPoint: {i.PickUpPoint}");
                Debug.WriteLine($"DirectedBy: {i.DirectedBy}");
                Debug.WriteLine($"WIthVech: {i.WIthVech}");
                Debug.WriteLine($"Remarks: [{i.Remarks}]");
            }
            else
            {
                Debug.WriteLine("Information: NULL");
            }

            Debug.WriteLine($"Addresses: {profile.Addresses?.Count ?? 0}");
            if (profile.Addresses != null)
            {
                foreach (var a in profile.Addresses)
                    Debug.WriteLine($"  Address -> IsPermanent: {a.IsPermanent} | [{a.FullAddress}]");
            }

            Debug.WriteLine($"Education: {profile.Education?.Count ?? 0}");
            if (profile.Education != null)
            {
                foreach (var e in profile.Education)
                    Debug.WriteLine($"  Education -> Level: {e.SchoolLevel} | School: [{e.SchoolName}] | Course: [{e.Course}] | Year: {e.YearGraduated}");
            }

            // ---- Normalize ----
            profile.EmployeeCode = (profile.EmployeeCode ?? "").Trim();
            profile.LastName = (profile.LastName ?? "").Trim().ToUpperInvariant();
            profile.FirstName = (profile.FirstName ?? "").Trim().ToUpperInvariant();
            profile.MiddleName = (profile.MiddleName ?? "").Trim().ToUpperInvariant();

            Debug.WriteLine("---------- NORMALIZED ----------");
            Debug.WriteLine($"EmployeeCode: [{profile.EmployeeCode}]");
            Debug.WriteLine($"LastName: [{profile.LastName}]");
            Debug.WriteLine($"FirstName: [{profile.FirstName}]");
            Debug.WriteLine($"MiddleName: [{profile.MiddleName}]");

            // ---- Validation ----
            var errors = ValidateProfile(profile, draft);
            if (errors.Count > 0)
            {
                Debug.WriteLine($"VALIDATION FAILED ({errors.Count} error(s)):");
                foreach (var err in errors)
                    Debug.WriteLine($"  - {err}");
                return JsonError(string.Join(" ", errors));
            }
            Debug.WriteLine("Validation passed.");

            var rest = string.Join(" ", new[] { profile.FirstName, profile.MiddleName }
                                        .Where(s => s.Length > 0));
            profile.FullName = profile.LastName + ", " + rest;
            Debug.WriteLine($"FullName: [{profile.FullName}]");

            // ---- Save ----
            try
            {
                Debug.WriteLine("Calling SaveEmployeeManage...");
                int result = await _emp.SaveEmployeeManage(profile, draft);
                Debug.WriteLine($"SaveEmployeeManage returned EmployeeId: {result}");

                if (result == 0)
                {
                    Debug.WriteLine("Save returned 0. Treating as failure.");
                    return JsonError("Failed to save employee details.");
                }

                Debug.WriteLine(draft ? "Draft saved successfully." : "Employee saved successfully.");
                return JsonSuccess(draft
                    ? "Draft saved."
                    : "Employee details saved successfully.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SAVE EXCEPTION:");
                Debug.WriteLine(ex.ToString());
                if (ex.InnerException != null)
                    Debug.WriteLine("INNER: " + ex.InnerException);

                return JsonError("A server error occurred. Nothing was saved.");
            }
            finally
            {
                Debug.WriteLine("==================== END SaveEmployee ====================");
            }
        }

        [HttpGet]
        public async Task<ActionResult> CheckEmployeeCode(string code)
        {
            Debug.WriteLine("INSIDE CHECK");
            code = (code ?? "").Trim();
            if (string.IsNullOrEmpty(code))
                return Json(new { exists = false }, JsonRequestBehavior.AllowGet);

            bool exists = await _emp.IsEmployeeExist(code);

            if (!exists)
                return JsonValidationError("Employee is Already Exist");

            return JsonSuccess(exists);
        }

        // ─────────────────────────────────────────────────────────────────
        // Mirrors the client-side RULES in EmployeesForm.cshtml
        // ─────────────────────────────────────────────────────────────────
        private static List<string> ValidateProfile(EmployeeProfile p, bool draft)
        {
            var errors = new List<string>();

            if (!Regex.IsMatch(p.EmployeeCode ?? "", @"^[A-Za-z0-9-]{3,30}$"))
                errors.Add("Employee code must be 3–30 letters, numbers or dashes.");

            // Drafts only need the employee code
            if (draft) return errors;

            var nameRe = @"^[A-Za-z][A-Za-z .'\-]{0,49}$";
            if (!Regex.IsMatch(p.LastName ?? "", nameRe)) errors.Add("Last name is invalid.");
            if (!Regex.IsMatch(p.FirstName ?? "", nameRe)) errors.Add("Given name is invalid.");
            if (!string.IsNullOrEmpty(p.MiddleName) && !Regex.IsMatch(p.MiddleName, nameRe))
                errors.Add("Middle name is invalid.");

            if (string.IsNullOrWhiteSpace(p.Process)) errors.Add("Process is required.");
            if (p.AgencyId <= 0) errors.Add("Agency is required.");
            if (p.DepartmentId == null || p.DepartmentId <= 0)
                errors.Add("Department is required.");

            var info = p.Information;
            if (info == null)
            {
                errors.Add("Personal information is required.");
                return errors;
            }

            if (info.DateOfBirth == null)
                errors.Add("Date of birth is required.");
            else
            {
                var dob = info.DateOfBirth.Value;
                var age = DateTime.Today.Year - dob.Year;
                if (dob > DateTime.Today.AddYears(-age)) age--;
                if (age < 18) errors.Add("Employee must be 18 years old or above.");
            }

            if (info.DateHired == null)
                errors.Add("Date hired is required.");
            else if (info.DateHired.Value.Date > DateTime.Today)
                errors.Add("Date hired cannot be in the future.");

            if (!Regex.IsMatch(info.ContactNumber ?? "", @"^09\d{9}$"))
                errors.Add("Mobile number must be 11 digits starting with 09.");

            if (info.PickUpPoint <= 0)
                errors.Add("Pick-up point is required.");

            if (!string.IsNullOrEmpty(info.SocialMedia) && info.SocialMedia.Length > 100)
                errors.Add("Social media is too long.");

            if (p.Addresses == null || !p.Addresses.Any(a => a.IsPermanent && !string.IsNullOrWhiteSpace(a.FullAddress)))
                errors.Add("Permanent address is required.");

            if (p.Education == null || !p.Education.Any(e => e.SchoolLevel == 2 && !string.IsNullOrWhiteSpace(e.SchoolName)))
                errors.Add("High school is required.");

            //foreach (var e in p.Education ?? Enumerable.Empty<EducationItem>())
            //{
            //    if (e.YearGraduated.HasValue && (e.YearGraduated < 1900 || e.YearGraduated > DateTime.Today.Year))
            //        errors.Add("Graduation year must be between 1900 and " + DateTime.Today.Year + ".");
            //}

            return errors;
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