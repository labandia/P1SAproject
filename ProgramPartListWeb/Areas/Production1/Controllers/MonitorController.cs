using ProgramPartListWeb.Areas.Production1.Interface;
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
    public class MonitorController : ExtendController
    {
        private readonly ISubassemblyRepository _manu;
        private readonly string certificatePath =
         @"\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Production1Awards\P1SA";

        private static readonly Dictionary<int, string> DepartmentFolders = new Dictionary<int, string>
        {
            { 1, "Molding" },
            { 2, "Press" },
            { 3, "Rotor" },
            { 4, "Winding" },
            { 5, "Circuit" },
            { 6, "Process Control" }
        };


        public MonitorController(ISubassemblyRepository manu) => _manu = manu;

        [HttpGet]
        public async Task<ActionResult> GetAllWinners(int DepartmentID)
        {
            var res = await _manu.GetListofP1SAWinners(DepartmentID);

            if (res == null)
                return JsonNotFound("No Awards Winnners Found");

            var winners = res.Select(w => new
            {
                w.FullName,
                w.EmployeeCode,
                w.DefectDescript,
                w.DateCreated,
                w.DepartmentID,
                ImageUrl = string.IsNullOrWhiteSpace(w.ProfileImage)
                    ? null
                    : Url.Action("DisplaytheImage", "Monitor",
                                 new { filename = w.ProfileImage, department = w.DepartmentID })
            }).ToList();

            return JsonSuccess(winners, "Get List Winners");
        }


        public ActionResult GetAwardeeImages()
        {
            try
            {
                if (!Directory.Exists(certificatePath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Network folder does not exist or is inaccessible.",
                        data = new string[0]
                    }, JsonRequestBehavior.AllowGet);
                }

                string[] allowedExtensions =
                {
                    ".jpg", ".jpeg", ".png",
                    ".gif", ".bmp", ".webp"
                };

                var images = Directory
                     .GetFiles(certificatePath, "Awardee*.*", SearchOption.TopDirectoryOnly)
                     .Where(file => allowedExtensions.Contains(
                         Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                     .Select(file => Path.GetFileName(file))
                     .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                     .ToList();

                return Json(new
                {
                    success = true,
                    count = images.Count,
                    data = images
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    data = new string[0]
                }, JsonRequestBehavior.AllowGet);
            }
        }

        private const string EmployeesFolder = @"\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower";


        public ActionResult DisplaytheImage(string filename, int department)
        {
            if (string.IsNullOrWhiteSpace(filename))
                return File(Server.MapPath("~/Content/Images/no-image.png"), "image/png");

            // Strip any directory info the caller tried to sneak in — keeps only the file name itself
            string safeFileName = Path.GetFileName(filename);

            if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName != filename)
            {
                // filename contained path separators / traversal — reject it
                return File(Server.MapPath("~/Content/Images/no-image.png"), "image/png");
            }

            string folderPath = GetEmployeeFolder(department);
            string fullPath = Path.Combine(folderPath, safeFileName);

            if (!System.IO.File.Exists(fullPath))
                return File(Server.MapPath("~/Content/Images/no-image.png"), "image/png");

            byte[] fileBytes = System.IO.File.ReadAllBytes(fullPath);
            return File(fileBytes, GetContentType(fullPath));
        }

        private static string GetContentType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".jpg":
                case ".jpeg":
                    return "image/jpeg";
                case ".gif":
                    return "image/gif";
                case ".bmp":
                    return "image/bmp";
                default:
                    return "image/png";
            }
        }

        public static string GetEmployeeFolder(int departmentId)
        {
            if (!DepartmentFolders.TryGetValue(departmentId, out string folderName))
                throw new InvalidOperationException($"No folder is mapped for DepartmentId {departmentId}.");

            return Path.Combine(EmployeesFolder, folderName);
        }


        // GET: Production1/Monitor
        public ActionResult Index(int id = 1)
        {
            ViewBag.ID = id;

            return View();
        }
    }
}