using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Spreadsheet;
using ProgramPartListWeb.Areas.Final.Interface;
using ProgramPartListWeb.Areas.Final.Model;
using ProgramPartListWeb.Utilities.DataAccess;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;

namespace ProgramPartListWeb.Areas.Final.Services
{
    public class UploadServices : IUploadServices
    {
        //===================================================================
        //=================== GET DATA ======================================
        //===================================================================
        public async Task<List<UploadProductionRecord>> GetListofUploadedData()
        {
            try
            {
                string query = $@"SELECT 
                                    U.RecordID,
                                    U.Line, 
                                    U.FinalShopOrder,
                                    U.ItemNo,
                                    U.Model,
                                    U.WC,
                                    U.PlanQty,
                                    U.Note,
									U.FinalFinishedDate,
								    U.FAStatus,
									U.ShipmentDate,
                                    U.PlanQty AS UploadPlanQty,
                                    O.PlanQty AS OrderPlanQty,

                                    FORMAT(U.PlanStartDate, 'MM/dd/yyyy') AS UploadPlanStartDate,
                                    FORMAT(O.PlanStartDate, 'MM/dd/yyyy') AS OrderPlanStartDate,

                                    CASE
                                        WHEN O.FinalShopOrder IS NULL THEN 'NEW DATA'
                                        ELSE 'UPDATED'
                                    END AS StatusCheck,

                                    U.IsApproved
                                FROM FanTraceabilityManufacturingUploadData U
                                LEFT JOIN FanTraceabilityManufacturingOrder O
                                    ON U.FinalShopOrder = O.FinalShopOrder";

                 return  await SqlDataAcess_Test.QueryAsync<UploadProductionRecord>(query, new { });
               
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return new List<UploadProductionRecord>();
            }
        }
        public async Task<(int totalrecords, int totalChanges)> GetNumberofUpdatedRecords()
        {
            int totalRecords = await SqlDataAcess_Test.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) AS TotalRecords
                    FROM FanTraceabilityManufacturingUploadData U
                    INNER JOIN FanTraceabilityManufacturingOrder O
                        ON U.FinalShopOrder = O.FinalShopOrder;");


            int totalchanges = await SqlDataAcess_Test.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) AS UpdatedCount
                    FROM FanTraceabilityManufacturingUploadData U
                    INNER JOIN FanTraceabilityManufacturingOrder O
                        ON U.FinalShopOrder = O.FinalShopOrder
                    WHERE U.PlanQty <> O.PlanQty
                       OR CAST(U.PlanStartDate AS DATE) <> CAST(O.PlanStartDate AS DATE);");

            return (totalRecords, totalchanges);
        }
        //===================================================================
        //=================== UPLOADING PROCESS =============================
        //===================================================================
        public async Task<bool> CheckApprovalAllUpdate(int recordID, bool check)
        {
            int rows = await SqlDataAcess_Test.ExecuteAsync($@"UPDATE FanTraceabilityManufacturingUploadData 
                 SET IsApproved = @IsApproved WHERE RecordID = @RecordID", new
            {
                RecordID = recordID,
                IsApproved = check
            });

            return rows > 0;
        }


        public async Task<bool> CheckApprovalForUploadedData(int recordID, bool check)
        {
            int rows = await SqlDataAcess_Test.ExecuteAsync($@"UPDATE FanTraceabilityManufacturingUploadData 
                 SET IsApproved = @IsApproved WHERE RecordID = @RecordID", new
            {
                RecordID = recordID,
                IsApproved = check
            });

            return rows > 0;
        }
       


        public async Task<bool> TransferDataUploadtoMain()
        {
            try
            {
                // Step 1 : Update All to Zero before transfer to main table
                await UpdateToZeroMainManufacturingOrder(); 



                var getApproveData = await SqlDataAcess_Test.QueryAsync<UploadDataModel>(@"SELECT 
                            U.RecordID,
	                        U.Line,
                            U.FinalShopOrder,
                            U.ItemNo,
                            U.Model,
                            U.WC,
                            U.PlanQty,
	                        U.PlanStartDate,
	                        U.DispatchDate,
	                        U.Note,
	                        U.FinalFinishedDate,
	                        U.FAStatus,
	                        U.ShipmentDate,
	                        U.ShipmentMode,
	                        U.WithSR,
	                        U.Remarks,
	                        U.OrderRemarks,
	                        U.OrderStatus,
                            U.PlanQty AS UploadPlanQty,
                            U.P1SA_C,
                            U.P1SA_M,
                            U.P1SA_R,
                            U.P1SA_P,
                            U.P1SA_W,
                            U.P1FA_FA,
                            U.P1FA_H,
                            U.M1,
                            FORMAT(U.PlanStartDate, 'MM/dd/yyyy') AS UploadPlanStartDate,
                       

                            U.IsApproved, 
							U.Operational
                        FROM FanTraceabilityManufacturingUploadData U ");

                if (getApproveData == null || getApproveData.Count == 0) return false;
                int count = 0;

                foreach (var item in getApproveData)
                {
                    // Check if  FinalShopOrder  and  Line is Exist to the FanTraceabilityManufacturingOrder
                    int isCount = await SqlDataAcess_Test.ExecuteScalarAsync<int>(
                              @"SELECT COUNT(1) FROM FanTraceabilityManufacturingOrder 
                            WHERE FinalShopOrder = @FinalShopOrder AND Line =@Line", new { item.FinalShopOrder, item.Line});

                    if (isCount == 0)
                    {
                        try
                        {
                            //Debug.WriteLine($@"INSERT HERE : ");
                            await SqlDataAcess_Test.ExecuteAsync($@"INSERT INTO FanTraceabilityManufacturingOrder (Line, FinalShopOrder, 
                                    ItemNo, Model, WC, PlanQty, PlanStartDate, DispatchDate, Note, FinalFinishedDate,
                                    FAStatus, ShipmentDate, ShipmentMode, WithSR, OrderRemarks, OrderStatus, Operational, P1SA_C, 
                                    P1SA_M, P1SA_R, P1SA_W, P1FA_FA, P1FA_H, M1, P1SA_P)
                                    VALUES
                                    (@Line, @FinalShopOrder, @ItemNo, @Model, @WC, @PlanQty, @PlanStartDate, @DispatchDate,
                                     @Note, @FinalFinishedDate, @FAStatus, @ShipmentDate, @ShipmentMode, @WithSR,
                                     @OrderRemarks, @OrderStatus, @Operational,  @P1SA_C, @P1SA_M, @P1SA_R, @P1SA_W, @P1FA_FA, @P1FA_H, @M1, @P1SA_P)", item);
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("DUPLIDCATE SKIP _---" + ex.Message);
                            continue;
                        }
                    }
                    else
                    {
                        try
                        {
                            //Debug.WriteLine($@"UPDATE HERE : ");
                            await SqlDataAcess_Test.ExecuteAsync($@"UPDATE FanTraceabilityManufacturingOrder SET 
                                    Line =@Line, WC =@WC, 
                                    DispatchDate =@DispatchDate, Note =@Note, FinalFinishedDate =@FinalFinishedDate, 
                                    FAStatus =@FAStatus, 
                                    WithSR =@WithSR,
                                    PlanQty =@PlanQty, PlanStartDate =@PlanStartDate, 
                                    P1SA_C =@P1SA_C, P1SA_M =@P1SA_M, P1SA_R =@P1SA_R, 
                                    P1SA_W =@P1SA_W, P1FA_FA =@P1FA_FA, 
                                    P1FA_H =@P1FA_H, M1 =@M1, P1SA_P =@P1SA_P
                                    WHERE  FinalShopOrder =@FinalShopOrder", item);
                        }
                        catch(Exception ex)
                        {
                            Debug.WriteLine("DUPLIDCATE SKIP _---" + ex.Message);
                            continue;
                        }
                    }

                    count++;
                }


                // After transfer, you might want to clear the upload table or mark records as processed
                await SqlDataAcess_Test.ExecuteAsync(@"DELETE FROM FanTraceabilityManufacturingUploadData", new { });
                await SqlDataAcess_Test.ExecuteAsync(@"DELETE FROM FanTraceabilityManufacturingUploadFailed", new { });

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());
                throw;
            }
        }


        public async Task UpdateToZeroMainManufacturingOrder()
        {
            await SqlDataAcess_Test.ExecuteAsync($@"UPDATE FanTraceabilityManufacturingOrder 
                 SET P1SA_C = 0, P1SA_M = 0, P1SA_R = 0, P1SA_W = 0, 
                     P1FA_FA = 0, P1FA_H = 0, M1 = 0, P1SA_P = 0", 
                 new {});
        }


        // public async Task<bool> TransferDataUploadtoMain()
        // {
        //     try
        //     {
        //         var getApproveData = await SqlDataAcess_Test.GetDataAsync<UploadDataModel>(@"SELECT 
        //                     U.RecordID,
        //                  U.Line,
        //                     U.FinalShopOrder,
        //                     U.ItemNo,
        //                     U.Model,
        //                     U.WC,
        //                     U.PlanQty,
        //                  U.PlanStartDate,
        //                  U.DispatchDate,
        //                  U.Note,
        //                  U.FinalFinishedDate,
        //                  U.FAStatus,
        //                  U.ShipmentDate,
        //                  U.ShipmentMode,
        //                  U.WithSR,
        //                  U.Remarks,
        //                  U.OrderRemarks,
        //                  U.OrderStatus,
        //                     U.PlanQty AS UploadPlanQty,
        //                     O.PlanQty AS OrderPlanQty,

        //                     FORMAT(U.PlanStartDate, 'MM/dd/yyyy') AS UploadPlanStartDate,
        //                     FORMAT(O.PlanStartDate, 'MM/dd/yyyy') AS OrderPlanStartDate,

        //                     CASE
        //                         WHEN O.FinalShopOrder IS NULL THEN 'NEW DATA'
        //                         ELSE 'UPDATED'
        //                     END AS StatusCheck,

        //                     U.IsApproved, 
        //U.Operational
        //                 FROM FanTraceabilityManufacturingUploadData U
        //                 LEFT JOIN FanTraceabilityManufacturingOrder O
        //                     ON U.FinalShopOrder = O.FinalShopOrder
        //                 WHERE
        //                     O.FinalShopOrder IS NULL
        //                     OR U.PlanQty <> O.PlanQty
        //                     OR CAST(U.PlanStartDate AS DATE) <> CAST(O.PlanStartDate AS DATE); ");

        //         if (getApproveData == null || getApproveData.Count == 0) return false;
        //         int count = 0;

        //         foreach (var item in getApproveData)
        //         {
        //             Debug.WriteLine("UPlOAD COUNT : " + count);
        //             //Debug.WriteLine($@"Line : {item.Line} - ShopOrder : {item.FinalShopOrder}");
        //             if (item.StatusCheck == "UPDATED")
        //             {
        //                 if (item.IsApproved)
        //                 {
        //                     Debug.WriteLine($@"UPDATE HERE : ");

        //                     // Updates the main table if the Approval is checked
        //                     await SqlDataAcess_Test.ExecuteAsync($@"UPDATE FanTraceabilityManufacturingOrder SET 
        //                         PlanQty =@PlanQty, PlanStartDate =@PlanStartDate WHERE 
        //                         FinalShopOrder =@FinalShopOrder", item);
        //                 }
        //             }
        //             else
        //             {
        //                 if (item.IsApproved)
        //                 {
        //                     int isCount = await SqlDataAcess_Test.ExecuteScalarAsync<int>(
        //                         @"SELECT COUNT(1) FROM FanTraceabilityManufacturingOrder 
        //                     WHERE FinalShopOrder = @FinalShopOrder", new { item.FinalShopOrder });

        //                     if (isCount == 0)
        //                     {
        //                         Debug.WriteLine($@"INSERT HERE : ");
        //                         await SqlDataAcess_Test.ExecuteAsync($@"INSERT INTO FanTraceabilityManufacturingOrder (Line, FinalShopOrder, ItemNo, Model, WC, PlanQty, PlanStartDate, DispatchDate, Note, FinalFinishedDate,
        //                             FAStatus, ShipmentDate, ShipmentMode, WithSR, OrderRemarks, OrderStatus, Operational)
        //                             VALUES
        //                             (@Line, @FinalShopOrder, @ItemNo, @Model, @WC, @PlanQty, @PlanStartDate, @DispatchDate,
        //                              @Note, @FinalFinishedDate, @FAStatus, @ShipmentDate, @ShipmentMode, @WithSR,
        //                              @OrderRemarks, @OrderStatus, @Operational)", item);
        //                     }
        //                 }


        //             }

        //             count++;
        //         }


        //         // After transfer, you might want to clear the upload table or mark records as processed
        //         await SqlDataAcess_Test.ExecuteAsync(@"DELETE FROM FanTraceabilityManufacturingUploadData", new { });
        //         await SqlDataAcess_Test.ExecuteAsync(@"DELETE FROM FanTraceabilityManufacturingUploadFailed", new { });

        //         return true;
        //     }
        //     catch (Exception ex)
        //     {
        //         Debug.WriteLine(ex.ToString());
        //         throw;
        //     }
        // }

        public async Task<List<UploadDataModel>> GetListofFailedData()
        {
            try
            {
                string query = $@"SELECT RecordID
                                  ,Line
                                  ,FinalShopOrder
                                  ,ItemNo
                                  ,Model
                                  ,WC
                                  ,PlanQty
                                  ,PlanStartDate
                                  ,DispatchDate
                                  ,Note
                                  ,FinalFinishedDate
                                  ,FAStatus
                                  ,ShipmentDate
                                  ,ShipmentMode
                                  ,WithSR
                                  ,Remarks
                                  ,OrderRemarks
                                  ,OrderStatus
                                  ,IsNext
                                  ,IsApproved
                                  ,Operational
                              FROM FanTraceabilityManufacturingUploadFailed";

                return await SqlDataAcess_Test.QueryAsync<UploadDataModel>(query, new { });

            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return new List<UploadDataModel>();
            }
        }

        public async Task<bool> CheckApprovalAllUploaded()
        {
            int rows = await SqlDataAcess_Test.ExecuteAsync(@"
            UPDATE FanTraceabilityManufacturingUploadData
            SET IsApproved = CASE
                        WHEN IsApproved = 1 THEN 0
                        ELSE 1
                     END");

            return rows > 0;
        }


        public async Task<bool> UploadDataToDatabase(ProductionRecord model, string tb)
        {
            int rows = 0;

            var parameters = new
            {
                model.Line,
                FinalShopOrder = model.ShopOrder,
                ItemNo = model.PartNo,
                model.Model,
                model.WC,
                PlanQty = model.Qty,
                PlanStartDate = DateTime.TryParse(model.PlanStart, out var ps) ? ps : (DateTime?)null,
                DispatchDate = model.DispatchDate,
                Note = model.Note ?? string.Empty,
                FinalFinishedDate = DateTime.TryParse(model.IfsFinish, out var ifs) ? ifs : (DateTime?)null,
                FAStatus = model.FaStatus,
                ShipmentDate = DateTime.TryParse(model.Shipment, out var ship) ? ship : (DateTime?)null,
                ShipmentMode = model.Mode,
                WithSR = model.WithSr,
                OrderStatus = 0,
                model.Operational,
                model.P1SA_C,
                model.P1SA_M,
                model.P1SA_R,
                model.P1SA_P,
                model.P1SA_W,
                model.P1FA_FA,
                model.P1FA_H,
                model.M1
            };

            if (tb == "FanTraceabilityManufacturingUploadFailed")
            {
                rows = await SqlDataAcess_Test.ExecuteAsync($@"INSERT INTO FanTraceabilityManufacturingUploadFailed
                    (
                        Line, FinalShopOrder, ItemNo, Model, WC,
                        PlanQty, PlanStartDate, DispatchDate, Note,
                        FinalFinishedDate, FAStatus, ShipmentDate,
                        ShipmentMode, WithSR, OrderStatus, Operational, 
                        P1SA_C, P1SA_M, P1SA_R, P1SA_W, P1FA_FA, P1FA_H, M1, P1SA_P
                    )
                    VALUES
                    (
                        @Line, @FinalShopOrder, @ItemNo, @Model, @WC,
                        @PlanQty, @PlanStartDate, @DispatchDate, @Note,
                        @FinalFinishedDate, @FAStatus, @ShipmentDate,
                        @ShipmentMode, @WithSR, @OrderStatus, @Operational, 
                        @P1SA_C, @P1SA_M, @P1SA_R, @P1SA_W, @P1FA_FA, @P1FA_H, @M1, @P1SA_P
                    );", parameters);
            }
            else
            {
                rows = await SqlDataAcess_Test.ExecuteAsync($@"
                IF NOT EXISTS (
                    SELECT 1
                    FROM FanTraceabilityManufacturingUploadData
                    WHERE FinalShopOrder = @FinalShopOrder
                      AND ItemNo = @ItemNo
                      AND Model = @Model
                )
                BEGIN
                    INSERT INTO {tb}
                    (
                        Line, FinalShopOrder, ItemNo, Model, WC,
                        PlanQty, PlanStartDate, DispatchDate, Note,
                        FinalFinishedDate, FAStatus, ShipmentDate,
                        ShipmentMode, WithSR, OrderStatus, Operational,
                        P1SA_C, P1SA_M, P1SA_R, P1SA_W, P1FA_FA, P1FA_H, M1, P1SA_P
                    )
                    VALUES
                    (
                        @Line, @FinalShopOrder, @ItemNo, @Model, @WC,
                        @PlanQty, @PlanStartDate, @DispatchDate, @Note,
                        @FinalFinishedDate, @FAStatus, @ShipmentDate,
                        @ShipmentMode, @WithSR, @OrderStatus, @Operational,
                        @P1SA_C, @P1SA_M, @P1SA_R, @P1SA_W, @P1FA_FA, @P1FA_H, @M1, @P1SA_P
                    );
                END", parameters);
            }

            return rows > 0;

        }

        public async Task<bool> UpsertUploadData(ProductionRecord model)
        {
            var parameters = new
            {
                model.Line,
                FinalShopOrder = model.ShopOrder,
                ItemNo = model.PartNo,
                model.Model,
                model.WC,
                PlanQty = model.Qty,
                PlanStartDate = DateTime.TryParse(model.PlanStart, out var ps) ? ps : (DateTime?)null,
                DispatchDate = model.DispatchDate,
                Note = model.Note ?? string.Empty,
                FinalFinishedDate = DateTime.TryParse(model.IfsFinish, out var ifs) ? ifs : (DateTime?)null,
                FAStatus = model.FaStatus,
                ShipmentDate = ParseExcelDate(model.Shipment),
                ShipmentMode = model.Mode,
                WithSR = model.WithSr,
                OrderStatus = 0,
                model.Operational,
                model.P1SA_C,
                model.P1SA_M,
                model.P1SA_R,
                model.P1SA_P,
                model.P1SA_W,
                model.P1FA_FA,
                model.P1FA_H,
                model.M1
            };

            Debug.WriteLine($@"
                                ========== ProductionRecord  ==========
                                Line          : {parameters.Line}
                                ShopOrder     : {parameters.FinalShopOrder}
                                PartNo        : {parameters.ItemNo}
                                Model         : {parameters.Model}
                                WC            : {parameters.WC}
                                Qty           : {parameters.PlanQty}
                                PlanStart     : {parameters.PlanStartDate:yyyy-MM-dd}
                                DispatchDate  : {parameters.DispatchDate}
                                Note          : {parameters.Note}
                           
                                FaStatus      : {parameters.FAStatus}
                                Shipment      : {parameters.ShipmentDate}
                                Mode          : {parameters.ShipmentMode}
                                WithSr        : {parameters.WithSR}
                                P1SA_C        : {parameters.P1SA_C}
                                P1SA_W        : {parameters.P1SA_W}
                                P1SA_M        : {parameters.P1SA_M}
                                P1SA_P        : {parameters.P1SA_P}
                                P1SA_R        : {parameters.P1SA_R}
                                P1FA_FA       : {parameters.P1FA_FA}
                                P1FA_H        : {parameters.P1FA_H}
                                M1            : {parameters.M1}
                                Operational   : {parameters.Operational}
                                ===============================================");

            int rows = await SqlDataAcess_Test.ExecuteAsync($@"IF EXISTS
                    (
                        SELECT 1
                        FROM FanTraceabilityManufacturingUploadData
                        WHERE FinalShopOrder = @FinalShopOrder
                          AND ItemNo = @ItemNo
                          AND Model = @Model
                    )
                    BEGIN
                        UPDATE FanTraceabilityManufacturingUploadData
                        SET
                            Line = @Line,
                            WC = @WC,
                            PlanQty = @PlanQty,
                            PlanStartDate = @PlanStartDate,
                            DispatchDate = @DispatchDate,
                            Note = @Note,
                            FinalFinishedDate = @FinalFinishedDate,
                            FAStatus = @FAStatus,
                            ShipmentDate = @ShipmentDate,
                            ShipmentMode = @ShipmentMode,
                            WithSR = @WithSR,
                            Operational = @Operational,
                            P1SA_C = @P1SA_C,
                            P1SA_M = @P1SA_M,
                            P1SA_R = @P1SA_R,
                            P1SA_P = @P1SA_P,
                            P1SA_W = @P1SA_W,
                            P1FA_FA = @P1FA_FA,
                            P1FA_H = @P1FA_H,
                            M1 = @M1
                        WHERE FinalShopOrder = @FinalShopOrder
                          AND ItemNo = @ItemNo
                          AND Model = @Model;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO FanTraceabilityManufacturingUploadData
                        (
                            Line, FinalShopOrder, ItemNo, Model, WC,
                            PlanQty, PlanStartDate, DispatchDate, Note,
                            FinalFinishedDate, FAStatus, ShipmentDate,
                            ShipmentMode, WithSR, OrderStatus, Operational,
                            P1SA_C, P1SA_M, P1SA_R, P1SA_W, P1FA_FA, P1FA_H, M1, P1SA_P
                        )
                        VALUES
                        (
                            @Line, @FinalShopOrder, @ItemNo, @Model, @WC,
                            @PlanQty, @PlanStartDate, @DispatchDate, @Note,
                            @FinalFinishedDate, @FAStatus, @ShipmentDate,
                            @ShipmentMode, @WithSR, @OrderStatus, @Operational,
                            @P1SA_C, @P1SA_M, @P1SA_R, @P1SA_W, @P1FA_FA, @P1FA_H, @M1, @P1SA_P
                        );
                    END", parameters);

            return rows > 0;
        }


        private DateTime? ParseExcelDate(string value)
        {
            // Empty Excel cell: save NULL
            if (string.IsNullOrWhiteSpace(value))
                return null;

            // Handle normal date strings, including 2026-09-25
            if (DateTime.TryParse(
                value.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime date))
            {
                return date.Date;
            }

            // Handle Excel serial date values, if the reader provides them as numbers
            if (double.TryParse(
                value.Trim(),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double serial))
            {
                try
                {
                    return DateTime.FromOADate(serial).Date;
                }
                catch (ArgumentException)
                {
                    return null;
                }
            }

            return null;
        }

    }
}