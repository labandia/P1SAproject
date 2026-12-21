using Dapper;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Office2010.ExcelAc;
using ProgramPartListWeb.Areas.PC.Models;
using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Utilities.DataAccess;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace ProgramPartListWeb.Areas.Production1.Repository
{
    public class P1EmployeesService : IP1EmployeesService
    {
        public async Task<List<EmployeeProfile>> GetEmployeeList(
            string search, 
            string code,
            int agencyId,
            bool? Gender,
            int DepartmentId, 
            int status, 
            int getTypes // 0 = for table display only, 1 = with related data
         )
        {
            try
            {
                
                // 1. Main employee details
                string employeeQuery = @"
                        SELECT
                            TOP 100
                            e.EmployeeId,
                            e.EmployeeCode,
                            e.FirstName,
                            e.MiddleName,
                            e.LastName,
                            e.FullName,
                            e.Process,
                            e.AgencyId,
                            e.DepartmentId,
                            e.StatusId,
                            a.Name as AgencyName
                        FROM P1SA_Employees e
                        INNER JOIN P1SA_Agencies a ON a.AgencyId = e.AgencyId 
                        WHERE 1 = 1 ";

                var employeeParameters = new DynamicParameters();

                // General search: FullName or EmployeeCode
                if (!string.IsNullOrWhiteSpace(search))
                {
                    employeeQuery += @"
                        AND (
                            e.FullName LIKE @Search
                            OR e.EmployeeCode LIKE @Search
                        )";

                    employeeParameters.Add("@Search", "%" + search.Trim() + "%");
                }

                if (agencyId != 0)
                {
                    employeeQuery += $@" AND e.AgencyId = @AgencyId ";
                    employeeParameters.Add("@AgencyId ", agencyId);

                }

                if (Gender.HasValue)
                {
                    employeeQuery += $@" AND e.Gender = @Gender ";  
                    employeeParameters.Add("@Gender ", Gender.Value);
                }

                if (status != 0)
                {
                    employeeQuery += $@" AND e.StatusId = @Status ";
                    employeeParameters.Add("@Status", status);
                }

                if(DepartmentId != 0)
                {
                    employeeQuery += $@" AND e.DepartmentId = @DepartmentId ";
                    employeeParameters.Add("@DepartmentId", DepartmentId);
                }
     
                employeeQuery += " ORDER BY e.FullName";

                var employees = await SqlDataAcess_Test
                      .QueryAsync<EmployeeProfile>(
                          employeeQuery, employeeParameters);
                //Debug.WriteLine($@"Employee Count: {employees.Count}");



                if (employees.Count == 0)
                    return employees;

                //// Build the employee ID list for related queries
                var employeeIds = employees
                    .Select(e => e.EmployeeId)
                    .ToList();

                // For Table Display 
                if(getTypes == 0) // 0 means fetch only employee list without related data
                {
                    return employees;
                }

                // 2. Employee information (1:1)
                string informationQuery = @"
                       SELECT  i.RecordID
                              ,i.EmployeeId
                              ,i.Gender
                              ,i.DateOfBirth
                              ,i.DateHired
                              ,i.DateResigned
                              ,i.ContactNumber
                              ,i.SocialMedia
                              ,i.PickUpPoint
                              ,i.DirectedBy
                              ,i.Category
                              ,i.WIthVech
                        FROM P1SA_EmployeesInformation i
                        WHERE i.EmployeeId IN @EmployeeIds;";

                var information = await SqlDataAcess_Test
                         .QueryAsync<EmployeeInformation>(
                             informationQuery,
                             new { EmployeeIds = employeeIds });


                // 3. Education (1:many)
                string educationQuery = @"
                     SELECT
                           ed.EducationId
                          ,ed.EmployeeId
                          ,ed.SchoolLevel
                          ,ed.SchoolName
                          ,ed.Course
                          ,ed.YearGraduated
                    FROM P1SA_EmployeesEducation ed
                    WHERE EmployeeId IN @EmployeeIds;";

                var education = await SqlDataAcess_Test
                    .QueryAsync<EmployeeEducation>(
                        educationQuery,
                        new { EmployeeIds = employeeIds });

                // 4. Addresses (1:many)
                string addressQuery = @"
                    SELECT a.AddressId
                          ,a.EmployeeId
                          ,a.FullAddress
                          ,a.IsPermanent
                      FROM P1SA_EmployeesAddress a
                    WHERE a.EmployeeId IN @EmployeeIds;";

                var addresses = await SqlDataAcess_Test
                    .QueryAsync<EmployeeAddress>(
                        addressQuery,
                        new { EmployeeIds = employeeIds });

                //5.Skills(1:many)
                    string skilledQuery = @"
                SELECT
                    SkillsCardId,
                    EmployeeId,
                    ProcessId,
                    TaskName,
                    SkilledName,
                    DepartmentId,
                    IsPersonal,
                    IsCrossed
                FROM P1SA_EmployeesSkilled
                WHERE EmployeeId IN @EmployeeIds;";

                var skilled = await SqlDataAcess_Test
                    .QueryAsync<EmployeeSkilled>(
                        skilledQuery,
                        new { EmployeeIds = employeeIds });

                //Map information by EmployeeId
                var informationLookup = information
                    .GroupBy(x => x.EmployeeId)
                    .ToDictionary(g => g.Key, g => g.First());

                var educationLookup = education
                    .GroupBy(x => x.EmployeeId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var addressLookup = addresses
                    .GroupBy(x => x.EmployeeId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var skilledLookup = skilled
                    .GroupBy(x => x.EmployeeId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                //Attach related data to each employee
                foreach (var employee in employees)
                {
                    EmployeeInformation info;
                    if (informationLookup.TryGetValue(
                        employee.EmployeeId, out info))
                    {
                        employee.Information = info;
                    }

                    List<EmployeeEducation> educationList;
                    if (educationLookup.TryGetValue(
                        employee.EmployeeId, out educationList))
                    {
                        employee.Education = educationList;
                    }

                    List<EmployeeAddress> addressList;
                    if (addressLookup.TryGetValue(
                        employee.EmployeeId, out addressList))
                    {
                        employee.Addresses = addressList;
                    }

                    //    List<EmployeeSkilled> skilledList;
                    //    if (skilledLookup.TryGetValue(
                    //        employee.EmployeeId, out skilledList))
                    //    {
                    //        employee.Skilled = skilledList;
                    //    }
                }


                return employees;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "GetEmployeeDetails Error: " + ex);

                throw;
            }

        }


        public async Task<EmployeeProfile> GetEmployeeDetails(int employeeId)
        {
            try
            {
                // 1. Get main employee record
                string employeeQuery = @"
                    SELECT TOP 1
                        e.EmployeeId,
                        e.EmployeeCode,
                        e.FirstName,
                        e.MiddleName,
                        e.LastName,
                        e.FullName,
                        e.Process,
                        e.AgencyId,
                        e.DepartmentId,
                        e.StatusId,
                        a.Name AS AgencyName
                    FROM P1SA_Employees e
                    INNER JOIN P1SA_Agencies a
                        ON a.AgencyId = e.AgencyId
                    WHERE e.EmployeeId = @EmployeeId;";

                var employees = await SqlDataAcess_Test
                    .QueryAsync<EmployeeProfile>(
                        employeeQuery,
                        new { EmployeeId = employeeId });

                var employee = employees.FirstOrDefault();

                if (employee == null)
                    return null;

                // 2. Get employee information (1:1)
                string informationQuery = @"
                        SELECT
                            i.RecordID,
                            i.EmployeeId,
                            i.Gender,
                            i.DateOfBirth,
                            i.DateHired,
                            i.DateResigned,
                            i.ContactNumber,
                            i.SocialMedia,
                            i.PickUpPoint,
                            i.DirectedBy,
                            i.Category,
                            i.WIthVech
                        FROM P1SA_EmployeesInformation i
                        WHERE i.EmployeeId = @EmployeeId;";

                var information = await SqlDataAcess_Test
                    .QueryAsync<EmployeeInformation>(
                        informationQuery,
                        new { EmployeeId = employeeId });

                employee.Information = information.FirstOrDefault();

                // 3. Get employee education (1:many)
                string educationQuery = @"
                        SELECT
                            ed.EducationId,
                            ed.EmployeeId,
                            ed.SchoolLevel,
                            ed.SchoolName,
                            ed.Course,
                            ed.YearGraduated
                        FROM P1SA_EmployeesEducation ed
                        WHERE ed.EmployeeId = @EmployeeId;";

                var education = await SqlDataAcess_Test
                    .QueryAsync<EmployeeEducation>(
                        educationQuery,
                        new { EmployeeId = employeeId });

                employee.Education = education.ToList();

                // 4. Get employee addresses (1:many)
                string addressQuery = @"
                        SELECT
                            a.AddressId,
                            a.EmployeeId,
                            a.FullAddress,
                            a.IsPermanent
                        FROM P1SA_EmployeesAddress a
                        WHERE a.EmployeeId = @EmployeeId;";

                var addresses = await SqlDataAcess_Test
                    .QueryAsync<EmployeeAddress>(
                        addressQuery,
                        new { EmployeeId = employeeId });

                employee.Addresses = addresses.ToList();

                // 5. Get employee image (1:1)
                string imageQuery = @"
                        SELECT
                            i.ImageId,
                            i.EmployeeId,
                            e.DepartmentId,
                            i.ImageFileName,
                            CASE e.DepartmentId
                                WHEN 1 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Molding'
                                WHEN 2 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Press'
		                        WHEN 3 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Rotor'
	                            WHEN 4 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Winding'
	                            WHEN 5 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Circuit'
	                            WHEN 6 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Process Control'
	                            WHEN 7 THEN '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\Final'
                                ELSE '\\172.29.1.5\sdpsyn01\Process Control\SystemImages\Manpower\'
                            END + i.ImageFileName AS ImageFullPath
                        FROM P1SA_EmployeeImages_Backup i
                        INNER JOIN P1SA_Employees e
                            ON e.EmployeeId = i.EmployeeId
                        WHERE i.EmployeeId = @EmployeeId;";

                var image = await SqlDataAcess_Test
                    .QueryAsync<ImageEmployee>(
                        imageQuery,
                        new { EmployeeId = employeeId });

                employee.Image = image.FirstOrDefault();

                return employee;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "GetEmployeeDetails Error: " + ex);

                throw;
            }
        }


        public async Task<bool> IsEmployeeExist(string employeeCode)
        {
            return await SqlDataAcess_Test.ExistsAsync($@"SELECT COUNT(1) FROM P1SA_Employees_TempV2
                              WHERE EmployeeCode = @EmployeeCode ", new
            {  EmployeeCode = employeeCode });
        }

        public async Task<int> SaveEmployeeManage(EmployeeProfile profile, bool draft)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            try
            {
                await SqlDataAcess_Test.ExecuteInTransactionAsync(async (conn, tx) =>
                {
                    profile.EmployeeId = await SqlDataAcess_Test.ExecuteScalarAsync<int>(
                        conn, tx,
                        @"INSERT INTO P1SA_Employees_TempV2
                    (EmployeeCode, FullName, FirstName, MiddleName, LastName,
                     Process, AgencyId, DepartmentId, StatusId)
                  VALUES
                    (@EmployeeCode, @FullName, @FirstName, @MiddleName, @LastName,
                     @Process, @AgencyId, @DepartmentId, @StatusId);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        new
                        {
                            profile.EmployeeCode,
                            profile.FullName,
                            profile.FirstName,
                            profile.MiddleName,
                            profile.LastName,
                            profile.Process,
                            profile.AgencyId,
                            profile.DepartmentId,
                            profile.StatusId
                        });


                    Debug.WriteLine($"Employee saved with ID: {profile.EmployeeId}");
                    // Drafts stop after the employee row
                    if (draft) return;

                    if (profile.Information != null)
                        await SaveInformationAsync(profile.EmployeeId, profile.Information);

                    if (profile.Addresses != null && profile.Addresses.Count > 0)
                        await SaveAddressAsync(profile.EmployeeId, profile.Addresses);

                    if (profile.Education != null && profile.Education.Count > 0)
                        await SaveEducationAsync(profile.EmployeeId, profile.Education);
                });

                return profile.EmployeeId;
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                throw new InvalidOperationException(
                    $"Employee code '{profile.EmployeeCode}' already exists.", ex);
            }


            //if (profile == null) throw new ArgumentNullException(nameof(profile));

            //try
            //{
            //    await SqlDataAcess_Test.ExecuteInTransactionAsync(async (conn, tx) =>
            //    {
            //        profile.EmployeeId = await SqlDataAcess_Test.ExecuteScalarAsync<int>(
            //            conn, tx,
            //            @"INSERT INTO P1SA_Employees_TempV2
            //            (EmployeeCode, FullName, FirstName, MiddleName, LastName,
            //             Process, AgencyId, DepartmentId, StatusId)
            //          VALUES
            //            (@EmployeeCode, @FullName, @FirstName, @MiddleName, @LastName,
            //             @Process, @AgencyId, @DepartmentId, @StatusId);
            //          SELECT CAST(SCOPE_IDENTITY() AS INT);",
            //            new
            //            {
            //                profile.EmployeeCode,
            //                profile.FullName,
            //                profile.FirstName,
            //                profile.MiddleName,
            //                profile.LastName,
            //                profile.Process,
            //                profile.AgencyId,
            //                profile.DepartmentId,
            //                profile.StatusId
            //            });

            //            Debug.WriteLine($"Employee saved with ID: {profile.EmployeeId}");   

            //        //await SaveInformationAsync(profile.EmployeeId, profile.Information);
            //        //await SaveAddressAsync(profile.EmployeeId, profile.Addresses);
            //        //await SaveEducationAsync(profile.EmployeeId, profile.Education);
            //        //await SaveSkillSetAsync(profile.EmployeeId, profile.Skilled);
            //    });

            //    return profile.EmployeeId;
            //}
            //catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            //{
            //    throw new InvalidOperationException(
            //        $"Employee code '{profile.EmployeeCode}' already exists.", ex);
            //}
        }

        // ---------- Public standalone versions (own transaction) ----------

        public async Task SaveInformationAsync(int EmployeeId, EmployeeInformation information)
        {       
            try
            {
                if (information == null)
                {
                    Debug.WriteLine("EmployeeInformation is NULL.");
                    return;
                }

                Debug.WriteLine("========== EMPLOYEE INFORMATION ==========");

                Debug.WriteLine($"EmployeeId: {information.EmployeeId}");

                // Gender and Category
                Debug.WriteLine($"Gender: {information.Gender}");
                Debug.WriteLine($"GenderText: {information.GenderText}");

                Debug.WriteLine($"Category: {information.Category}");
                Debug.WriteLine($"CategoryText: {information.CategoryText}");

                // Personal Information
                Debug.WriteLine($"DateOfBirth: {information.DateOfBirth}");
                Debug.WriteLine($"DateHired: {information.DateHired}");
                Debug.WriteLine($"DateResigned: {information.DateResigned}");
                Debug.WriteLine($"IsResigned: {information.IsResigned}");

                // Contact Information
                Debug.WriteLine($"ContactNumber: {information.ContactNumber}");
                Debug.WriteLine($"SocialMedia: {information.SocialMedia}");
                Debug.WriteLine($"PickUpPoint: {information.PickUpPoint}");
                Debug.WriteLine($"DirectedBy: {information.DirectedBy}");

                // Employment Information
                Debug.WriteLine($"JobTitleId: {information.JobTitleId}");
                Debug.WriteLine($"Remarks: {information.Remarks}");

                // Audit Information
                Debug.WriteLine($"CreatedAt: {information.CreatedAt}");
                Debug.WriteLine($"UpdatedAt: {information.UpdatedAt}");

                Debug.WriteLine("==========================================");

                // Your INSERT query can go here.
                int resultcheck = await SqlDataAcess_Test.ExecuteAsync(
                    @"INSERT INTO P1SA_EmployeesInformation_TempV2 (EmployeeId, Gender, DateOfBirth, DateHired, ContactNumber, SocialMedia, PickUpPoint, WIthVech)
                       VALUES (@EmployeeId, @Gender, @DateOfBirth, @DateHired, @ContactNumber, @SocialMedia, @PickUpPoint, @WIthVech)",
                    new {
                        EmployeeId = EmployeeId,
                        Gender = information.Gender,
                        DateOfBirth = information.DateOfBirth,
                        DateHired = information.DateHired,
                        ContactNumber = information.ContactNumber,
                        SocialMedia = information.SocialMedia,
                        PickUpPoint = information.PickUpPoint,
                        WIthVech = information.WIthVech
                    });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving employee information: {ex}");
                throw;
            }

        }

        public async Task SaveAddressAsync(int EmployeeId, List<EmployeeAddress> addressList)
        {
            try
            {
                if (addressList == null)
                {
                    Debug.WriteLine("EmployeeInformation is NULL.");
                    return;
                }

                Debug.WriteLine("========== ADDRESS INFORMATION ==========");

                foreach (var address in addressList)
                {
                    Debug.WriteLine($"EmployeeId: {EmployeeId}");
                    Debug.WriteLine($"Address: {address.FullAddress}");
                    Debug.WriteLine($"IsPermanent: {address.IsPermanent}");

                    int resultcheck =  await SqlDataAcess_Test.ExecuteAsync(
                        @"INSERT INTO P1SA_EmployeesAddress_TempV2
                        (EmployeeId, FullAddress, IsPermanent)
                        VALUES
                        (@EmployeeId, @FullAddress, @IsPermanent)",
                        new
                        {
                            EmployeeId = EmployeeId,
                            FullAddress = address.FullAddress,
                            IsPermanent = address.IsPermanent
                        });

                }


            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving employee information: {ex}");
                throw;
            }


        }

        public async Task SaveEducationAsync(int EmployeeId, List<EmployeeEducation> educationList)
        {
            try
            {
                if (educationList == null)
                {
                    Debug.WriteLine("EmployeeInformation is NULL.");
                    return;
                }

                Debug.WriteLine("========== EDUCATION INFORMATION ==========");

                foreach (var education in educationList)
                {
                    Debug.WriteLine($"EmployeeId: {EmployeeId}");
                    Debug.WriteLine($"SchoolLevel: {education.SchoolLevel}");
                    Debug.WriteLine($"SchoolName: {education.SchoolName}");
                    Debug.WriteLine($"Course: {education.Course}");
                    Debug.WriteLine($"YearGraduated: {education.YearGraduated}");

                    await SqlDataAcess_Test.ExecuteAsync(
                        @"INSERT INTO P1SA_EmployeesEducation_TempV2
                          (EmployeeId, SchoolLevel, SchoolName, Course, YearGraduated)
                        VALUES
                         (@EmployeeId, @SchoolLevel, @SchoolName,  @Course, @YearGraduated)",
                    new
                       {
                           EmployeeId = EmployeeId,
                           SchoolLevel = education.SchoolLevel,
                           SchoolName = education.SchoolName,
                           Course = education.Course,
                           YearGraduated = education.YearGraduated
                       });
                }
                //Debug.WriteLine($"EmployeeId: {information.EmployeeId}");

                //// Gender and Category
                //Debug.WriteLine($"Gender: {information.Gender}");
                //Debug.WriteLine($"GenderText: {information.GenderText}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving employee information: {ex}");
                throw;
            }
        }

        public async Task SaveSkillSetAsync(int EmployeeId, List<EmployeeSkilled> processlist)
        {
            try
            {
                if (processlist == null)
                {
                    Debug.WriteLine("SkillList  is NULL.");
                    return;
                }

                Debug.WriteLine("========== SKILLS INFORMATION ==========");

                foreach (var emp in processlist)
                {
                    Debug.WriteLine($"EmployeeId: {EmployeeId}");
                    Debug.WriteLine($"ProcessId: {emp.ProcessId}");
                    Debug.WriteLine($"DepartmentId: {emp.DepartmentId}");

                    int resultcheck = await SqlDataAcess_Test.ExecuteAsync(
                        @"INSERT INTO P1SA_SkillsCard
                        (EmployeeId, ProcessId, DepartmentId)
                        VALUES
                        (@EmployeeId, @ProcessId, @DepartmentId)",
                        new
                        {
                            EmployeeId = EmployeeId,
                            ProcessId = emp.ProcessId,
                            DepartmentId = emp.DepartmentId
                        });

                }


            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving employee information: {ex}");
                throw;
            }

        }















        public async Task<List<ProcessEmployee>> LoadProcessData(int DepartmentId)
        {
            return await SqlDataAcess_Test.QueryAsync<ProcessEmployee>($@"SELECT ProcessId
                          ,ProcessName
                          ,DepartmentId
                      FROM P1SA_EmployeeProcess WHERE DepartmentId =@DepartmentId ", new
            {
                DepartmentId
            });
        }

        public async Task<int> AddProcessData(ProcessEmployee emp)
        {
            return await SqlDataAcess_Test.ExecuteAsync($@"INSERT INTO P1SA_EmployeeProcess(ProcessName,DepartmentId)
                VALUES (@ProcessName, @DepartmentId)", new
            {
                ProcessName =  emp.ProcessName,
                DepartmentId = emp.DepartmentId
            });
        }

        public Task<int> EditProcessPerEmployee(int Employeeid, int processID)
        {
            throw new NotImplementedException();
        }

        public Task<int> DeleteSkillEmployee(int EmployeeId)
        {
            throw new NotImplementedException();
        }

        public Task SaveSkillSetAsync(int EmployeeId, List<ProcessEmployee> processlist)
        {
            throw new NotImplementedException();
        }

        public async Task<OverAllManpower> GetEmployeeSummaryReport()
        {
            try
            {
                // Get manpower totals grouped by company / agency
                var getAgencySummary =
                    await SqlDataAcess_Test.QueryAsync<CompanyManpower>(@"
                     SELECT
                        a.AgencyId,
                        a.Name AS Company,
                        SUM(CASE WHEN i.Gender = 0 THEN 1 ELSE 0 END) AS Boys,
                        SUM(CASE WHEN i.Gender = 1 THEN 1 ELSE 0 END) AS Girls,
                        COUNT(i.EmployeeId) AS Totals
                    FROM P1SA_Agencies a
                    LEFT JOIN P1SA_Employees e
                        ON e.AgencyId = a.AgencyId
                    LEFT JOIN P1SA_EmployeesInformation i
                        ON i.EmployeeId = e.EmployeeId
                    GROUP BY
                        a.AgencyId,
                        a.Name
                    ORDER BY
                        a.AgencyId;
                ");

                // Get manpower totals grouped by pickup point / address
                var getAddressSummary =
                    await SqlDataAcess_Test.QueryAsync<AddressManpower>(@"
                SELECT
                    i.PickUpPoint,
                    SUM(CASE WHEN i.Gender = 0 THEN 1 ELSE 0 END) AS Boys,
                    SUM(CASE WHEN i.Gender = 1 THEN 1 ELSE 0 END) AS Girls,
                    COUNT(*) AS Total
                FROM P1SA_Employees e
                INNER JOIN P1SA_EmployeesInformation i
                    ON i.EmployeeId = e.EmployeeId
                GROUP BY i.PickUpPoint
                ORDER BY i.PickUpPoint;
            ");

                // Return both datasets
                return new OverAllManpower
                {
                    company = getAgencySummary,
                    address = getAddressSummary
                };
            }
            catch (Exception ex)
            {
                // Log the exception if logging is available
                Debug.WriteLine(ex.Message);
                throw;
            }
        }

        public async Task<ImageEmployee> GetEmployeeImage(int empid)
        {
            // 5. Get employee image (1:1)
            string imageQuery = @"
                    DECLARE @Year INT = YEAR(GETDATE());
                    DECLARE @StartDate DATE = DATEFROMPARTS(@Year, 1, 1);
                    DECLARE @EndDate DATE = DATEFROMPARTS(@Year + 1, 1, 1);

                    SELECT
 
                        COUNT(DISTINCT CASE
                            WHEN a.TimeIn IS NOT NULL
                            THEN a.WorkDate
                        END) AS TotalPresentDays,

                        COUNT(DISTINCT CASE
                            WHEN lt.LateMinutes > 0
                            THEN a.WorkDate
                        END) AS TotalLateCheckIns,

                        SUM(ISNULL(lt.LateMinutes, 0)) AS TotalLateMinutes

                    FROM dbo.P1SA_Employees e

                    LEFT JOIN dbo.P1SA_AttendanceMonitor a
                        ON a.EmployeeId = e.EmployeeId
                        AND a.WorkDate >= @StartDate
                        AND a.WorkDate < @EndDate
                        AND ISNULL(a.IsDeleted, 0) = 0

                    OUTER APPLY
                    (
                        SELECT
                            CASE
                                WHEN TRY_CONVERT(TIME, a.LateTime) IS NOT NULL
                                THEN DATEDIFF(
                                    MINUTE,
                                    CAST('00:00:00' AS TIME),
                                    TRY_CONVERT(TIME, a.LateTime)
                                )
                                ELSE 0
                            END AS LateMinutes
                    ) lt

                    WHERE ISNULL(e.IsDeleted, 0) = 0

                    GROUP BY
                        e.EmployeeId,
                        e.EmployeeCode,
                        e.FullName,
                        e.Process,
                        e.DepartmentId,
                        e.AgencyName

                    ORDER BY e.FullName;
            ";

            return await SqlDataAcess_Test
                .QuerySingleOrDefaultAsync<ImageEmployee>(
                    imageQuery,
                    new { EmployeeId = empid });
        }

        public async Task<EmployeeAttendanceOverview> GetEmployeeAttendanceOverview(int employeeId)
        {
            string query = $@"DECLARE @Year INT = YEAR(GETDATE());

                        DECLARE @StartDate DATE = DATEFROMPARTS(@Year, 1, 1);
                        DECLARE @EndDate DATE = DATEFROMPARTS(@Year + 1, 1, 1);

                        SELECT
 
                            COUNT(DISTINCT CASE
                                WHEN a.TimeIn IS NOT NULL
                                THEN a.WorkDate
                            END) AS TotalPresentDays,

                            COUNT(DISTINCT CASE
                                WHEN lt.LateMinutes > 0
                                THEN a.WorkDate
                            END) AS TotalLateCheckIns,

                            SUM(ISNULL(lt.LateMinutes, 0)) AS TotalLateMinutes

                        FROM dbo.P1SA_Employees e

                        LEFT JOIN dbo.P1SA_AttendanceMonitor a
                            ON a.EmployeeId = e.EmployeeId
                            AND a.WorkDate >= @StartDate
                            AND a.WorkDate < @EndDate
                            AND ISNULL(a.IsDeleted, 0) = 0 

                        OUTER APPLY
                        (
                            SELECT
                                CASE
                                    WHEN TRY_CONVERT(TIME, a.LateTime) IS NOT NULL
                                    THEN DATEDIFF(
                                        MINUTE,
                                        CAST('00:00:00' AS TIME),
                                        TRY_CONVERT(TIME, a.LateTime)
                                    )
                                    ELSE 0
                                END AS LateMinutes
                        ) lt

                        WHERE ISNULL(e.IsDeleted, 0) = 0  AND e.EmployeeId = @EmployeeId

                        GROUP BY
                            e.EmployeeId,
                            e.EmployeeCode,
                            e.FullName,
                            e.Process,
                            e.DepartmentId,
                            e.AgencyName

                        ORDER BY e.FullName;";

            return await SqlDataAcess_Test
              .QuerySingleOrDefaultAsync<EmployeeAttendanceOverview>(
                  query,
                  new { EmployeeId = employeeId });
        }
    }
}