using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using Autodesk.Revit.UI;
using System.Threading.Tasks;
using System.Windows;
using Application = Autodesk.Revit.ApplicationServices.Application;
using MessageBox = System.Windows.MessageBox;
using System.Collections;
using OfficeOpenXml; //EPPlus

namespace VSolution
{
    public class ExcelUtils
    {

        //==================================================================================
        /// <summary>
        /// Import data from Excel file.
        /// </summary>
        public static void GetDataFromExcel(string path_Excel,
                                    int sheetExcelNumber,
                                    int col_Excel_Import_Start_Number,      // Cột Excel chứa data bắt đầu Import, bắt đầu 1
                                    int row_Excel_Import_Start_Number,      // Dòng Excel chứa data bắt đầu Import, bắt đầu 1
                                    int col_Excel_Standard,                 // Cột Excel chứa giá trị liên tục, bắt đầu 1
                                    int row_Excel_Standard,                 // Dòng Excel chứa giá trị liên tục, bắt đầu 1
                                    int array_Size_Col,                     // Số cột ban đầu của Table Data
                                    int array_Size_Row,                     // Số dòng ban đầu của Table Data
                                    out string[,] table_Data, out int numberOfColumn, out int numberOfRow)
        {
            // Tạo mảng để đưa data vào từ file Excel
            table_Data = new string[array_Size_Row, array_Size_Col];

            ExcelPackage excelPackage = new ExcelPackage();
            var stream = File.OpenRead(path_Excel);
            excelPackage.Load(stream);
            ExcelWorksheet workSheet = excelPackage.Workbook.Worksheets[sheetExcelNumber];

            // Đếm số cột có giá trị trong file Excel
            bool stopCol = false;
            int col_Total_Number = col_Excel_Import_Start_Number;
            int col_First_Number = col_Excel_Import_Start_Number;
            int col_Number = col_Excel_Import_Start_Number;

            while (stopCol == false)
            {
                if (string.IsNullOrEmpty(workSheet.Cells[row_Excel_Standard, col_Number].Text))
                {
                    stopCol = true;
                }
                if (!string.IsNullOrEmpty(workSheet.Cells[row_Excel_Standard, col_Number].Text))
                {
                    col_Number++;
                }
            }
            col_Total_Number = col_Number - col_First_Number;

            // Đưa dữ liệu từ file Excel vào mảng
            bool stopRow = false;
            int row_Table = 0;
            while (stopRow == false)
            {
                for (int col = 0; col < col_Total_Number; col++)
                {
                    if (!string.IsNullOrEmpty(workSheet.Cells[row_Table + row_Excel_Import_Start_Number, col + col_Excel_Import_Start_Number].Text))
                    {
                        table_Data[row_Table, col] = workSheet.Cells[row_Table + row_Excel_Import_Start_Number, col + col_Excel_Import_Start_Number].Text;
                    }
                }
                row_Table++;
                if (string.IsNullOrEmpty(workSheet.Cells[row_Table + row_Excel_Import_Start_Number, col_Excel_Standard].Text))
                {
                    stopRow = true;
                }
            }

            // Số dòng trong mảng
            numberOfRow = row_Table;
            // Số cột trong mảng
            numberOfColumn = col_Total_Number;
        }


        public static void CreateNewExcelDataFile()
        {
            string pathExcel = @"";
            ExcelPackage excelPackage = new ExcelPackage();
            ExcelWorksheet workSheet = null;
            workSheet = excelPackage.Workbook.Worksheets.Add("Sheet 1");

            ExcelRange cell = workSheet.Cells[1, 1];
            cell.Value = "value";

            excelPackage.Workbook.Worksheets[1].Select();
            excelPackage.SaveAs(new FileInfo(pathExcel));
        }


    }
}
