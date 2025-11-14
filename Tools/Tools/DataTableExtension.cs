using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace Tools
{
    public static class DataTableExtension
    {
        /// <summary>
        /// 將 DataTable 轉換為 List<T>
        /// </summary>
        public static List<T> ToList<T>(this DataTable dt) where T : new()
        {
            var list = new List<T>();
            var properties = typeof(T).GetProperties();

            foreach (DataRow row in dt.Rows)
            {
                var item = new T();
                foreach (var property in properties)
                {
                    if (dt.Columns.Contains(property.Name) && row[property.Name] != DBNull.Value)
                    {
                        property.SetValue(item, Convert.ChangeType(row[property.Name], property.PropertyType), null);
                    }
                }
                list.Add(item);
            }

            return list;
        }

        /// <summary>
        /// 將 DataTable 轉換為 Dictionary，使用指定欄位作為 Key
        /// </summary>
        public static Dictionary<TKey, DataRow> ToDictionary<TKey>(this DataTable dt, string keyColumnName)
        {
            return dt.AsEnumerable().ToDictionary(row => (TKey)row[keyColumnName]);
        }

        /// <summary>
        /// 檢查 DataTable 是否為空或沒有資料列
        /// </summary>
        public static bool IsNullOrEmpty(this DataTable dt)
        {
            return dt == null || dt.Rows.Count == 0;
        }

        /// <summary>
        /// 取得第一列資料，如果沒有資料則返回 null
        /// </summary>
        public static DataRow FirstOrDefault(this DataTable dt)
        {
            return dt.IsNullOrEmpty() ? null : dt.Rows[0];
        }

        /// <summary>
        /// 取得最後一列資料，如果沒有資料則返回 null
        /// </summary>
        public static DataRow LastOrDefault(this DataTable dt)
        {
            return dt.IsNullOrEmpty() ? null : dt.Rows[dt.Rows.Count - 1];
        }

        /// <summary>
        /// 轉換為 CSV 格式字串
        /// </summary>
        public static string ToCsv(this DataTable dt, bool includeHeader = true)
        {
            var sb = new StringBuilder();

            if (includeHeader)
            {
                var columnNames = dt.Columns.Cast<DataColumn>().Select(column => column.ColumnName);
                sb.AppendLine(string.Join(",", columnNames));
            }

            foreach (DataRow row in dt.Rows)
            {
                var fields = row.ItemArray.Select(field =>
                {
                    var value = field?.ToString() ?? string.Empty;
                    // 如果包含逗號、引號或換行，需要用引號包圍並轉義引號
                    if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                    {
                        return "\"" + value.Replace("\"", "\"\"") + "\"";
                    }
                    return value;
                });
                sb.AppendLine(string.Join(",", fields));
            }

            return sb.ToString();
        }

        /// <summary>
        /// 複製指定的欄位到新的 DataTable
        /// </summary>
        public static DataTable SelectColumns(this DataTable dt, params string[] columnNames)
        {
            var newDt = new DataTable();

            foreach (var columnName in columnNames)
            {
                if (dt.Columns.Contains(columnName))
                {
                    newDt.Columns.Add(columnName, dt.Columns[columnName].DataType);
                }
            }

            foreach (DataRow row in dt.Rows)
            {
                var newRow = newDt.NewRow();
                foreach (var columnName in columnNames)
                {
                    if (dt.Columns.Contains(columnName))
                    {
                        newRow[columnName] = row[columnName];
                    }
                }
                newDt.Rows.Add(newRow);
            }

            return newDt;
        }

        /// <summary>
        /// 篩選資料列
        /// </summary>
        public static DataTable Filter(this DataTable dt, Func<DataRow, bool> predicate)
        {
            var filteredRows = dt.AsEnumerable().Where(predicate);
            return filteredRows.Any() ? filteredRows.CopyToDataTable() : dt.Clone();
        }

        /// <summary>
        /// 移除重複的資料列
        /// </summary>
        public static DataTable RemoveDuplicates(this DataTable dt)
        {
            return dt.AsEnumerable().Distinct(DataRowComparer.Default).CopyToDataTable();
        }

        /// <summary>
        /// 移除指定欄位的重複資料列
        /// </summary>
        public static DataTable RemoveDuplicates(this DataTable dt, params string[] columnNames)
        {
            var distinctRows = dt.AsEnumerable()
                .GroupBy(row => string.Join("|", columnNames.Select(col => row[col]?.ToString() ?? string.Empty)))
                .Select(group => group.First());

            return distinctRows.Any() ? distinctRows.CopyToDataTable() : dt.Clone();
        }

        /// <summary>
        /// 加入新欄位並設定預設值
        /// </summary>
        public static DataTable AddColumn(this DataTable dt, string columnName, Type dataType, object defaultValue = null)
        {
            if (!dt.Columns.Contains(columnName))
            {
                var column = dt.Columns.Add(columnName, dataType);
                if (defaultValue != null)
                {
                    column.DefaultValue = defaultValue;
                    foreach (DataRow row in dt.Rows)
                    {
                        row[columnName] = defaultValue;
                    }
                }
            }
            return dt;
        }

        /// <summary>
        /// 取得指定欄位的所有值（去除重複）
        /// </summary>
        public static List<T> GetDistinctValues<T>(this DataTable dt, string columnName)
        {
            return dt.AsEnumerable()
                .Select(row => row[columnName])
                .Where(value => value != DBNull.Value)
                .Cast<T>()
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// 排序 DataTable
        /// </summary>
        public static DataTable Sort(this DataTable dt, string columnName, bool ascending = true)
        {
            var sortedRows = ascending
                ? dt.AsEnumerable().OrderBy(row => row[columnName])
                : dt.AsEnumerable().OrderByDescending(row => row[columnName]);

            return sortedRows.Any() ? sortedRows.CopyToDataTable() : dt.Clone();
        }

        /// <summary>
        /// 轉換為 HTML Table
        /// </summary>
        public static string ToHtmlTable(this DataTable dt, string tableClass = "")
        {
            var sb = new StringBuilder();
            var classAttr = string.IsNullOrEmpty(tableClass) ? "" : $" class=\"{tableClass}\"";

            sb.AppendLine($"<table{classAttr}>");

            // Header
            sb.AppendLine("  <thead>");
            sb.AppendLine("    <tr>");
            foreach (DataColumn column in dt.Columns)
            {
                sb.AppendLine($"      <th>{HtmlEncode(column.ColumnName)}</th>");
            }
            sb.AppendLine("    </tr>");
            sb.AppendLine("  </thead>");

            // Body
            sb.AppendLine("  <tbody>");
            foreach (DataRow row in dt.Rows)
            {
                sb.AppendLine("    <tr>");
                foreach (var item in row.ItemArray)
                {
                    sb.AppendLine($"      <td>{HtmlEncode(item?.ToString() ?? "")}</td>");
                }
                sb.AppendLine("    </tr>");
            }
            sb.AppendLine("  </tbody>");

            sb.AppendLine("</table>");
            return sb.ToString();
        }

        /// <summary>
        /// 簡單的 HTML 編碼
        /// </summary>
        private static string HtmlEncode(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            return text
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }

        /// <summary>
        /// 合併多個 DataTable
        /// </summary>
        public static DataTable Merge(this DataTable dt, params DataTable[] tables)
        {
            var result = dt.Copy();
            foreach (var table in tables)
            {
                result.Merge(table);
            }
            return result;
        }

        /// <summary>
        /// 取得欄位名稱列表
        /// </summary>
        public static List<string> GetColumnNames(this DataTable dt)
        {
            return dt.Columns.Cast<DataColumn>().Select(col => col.ColumnName).ToList();
        }

        /// <summary>
        /// 檢查是否包含指定的欄位
        /// </summary>
        public static bool HasColumn(this DataTable dt, string columnName)
        {
            return dt.Columns.Contains(columnName);
        }

        /// <summary>
        /// 檢查是否包含所有指定的欄位
        /// </summary>
        public static bool HasColumns(this DataTable dt, params string[] columnNames)
        {
            return columnNames.All(col => dt.Columns.Contains(col));
        }

        /// <summary>
        /// 重新命名欄位
        /// </summary>
        public static DataTable RenameColumn(this DataTable dt, string oldName, string newName)
        {
            if (dt.Columns.Contains(oldName))
            {
                dt.Columns[oldName].ColumnName = newName;
            }
            return dt;
        }

        /// <summary>
        /// 取得指定索引範圍的資料
        /// </summary>
        public static DataTable GetRange(this DataTable dt, int startIndex, int count)
        {
            var rows = dt.AsEnumerable().Skip(startIndex).Take(count);
            return rows.Any() ? rows.CopyToDataTable() : dt.Clone();
        }

        /// <summary>
        /// 分頁取得資料
        /// </summary>
        public static DataTable GetPage(this DataTable dt, int pageNumber, int pageSize)
        {
            var startIndex = (pageNumber - 1) * pageSize;
            return dt.GetRange(startIndex, pageSize);
        }
    }
}
