using DocumentFormat.OpenXml.Spreadsheet;
using static Common.GlobalConstants;
using GC = Backend.GlobalConstants;

namespace Backend.Base
{
    public abstract class BaseRepo : SqlUtils
    {
        public TempIdServiceI _tempIdService;
        protected readonly Serilog.ILogger _log;

        public BaseRepo(IServiceProvider serviceProvider)
        {
            _log = Log.Logger;

            // Create a scoped service provider
            using var scope = serviceProvider.CreateScope();
            _tempIdService = scope.ServiceProvider.GetRequiredService<TempIdServiceI>(); 
        }


        protected void VersionIncrement(VersionI entity)
        {
            if (entity.Version == null)
                entity.Version = 0;
            
            entity.Version++;
            entity.Updated = DateTimeOffset.UtcNow;
        }

        public async Task<VersionInfo> GetVersion(int nr, string table)
        {
            return await GetVersion(Convert.ToInt64(nr), table, "nr");
        }

        public async Task<VersionInfo> GetVersion(long id, string table)
        {
            return await GetVersion(id, table, "id");
        }

        public static async Task<VersionInfo> GetVersion(long id, string table, string field)
        {
            var sql = "SELECT Version, Timestamp "
                    + "FROM " + table + " "
                    + "WHERE " + field + " = @Id";
            try
            {
                using var conn = Sql.GetConnection();
                var result = await conn.QuerySingleAsync<VersionInfo>(sql, new { Id = id });
                return result;
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    "Sql failed: {Sql}",
                    sql);
                throw;
            }
        }

        public async Task<string> GetCode(long id, string table)
        {
            var sql = "SELECT Code "
                     + "FROM " + table + " "
                     + "WHERE id = @Id";
            try
            {
                using var conn = Sql.GetConnection();
                var result = await conn.QuerySingleAsync<string>(sql, new { Id = id });
                return result;
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    "Sql failed: {Sql}",
                    sql);
                throw;
            }
        }


        public async Task<List<T>> GetList<T>(string sql, object? parameters = null)
        {
            try
            {
                using var conn = Sql.GetConnection();
                var result = await conn.QueryAsync<T>(sql, parameters);
                return result.ToList();
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    "Sql failed: {Sql}",
                    sql);

                throw;
            }
        }

        public string GetSqlAndClause(string? parameter, string parameterName, DynamicParameters parameters, 
            string columnName, _BaseSearch search)
        {
            if (string.IsNullOrWhiteSpace(parameter))
                return string.Empty;

            if (search.TextFieldDelimiterType == TextSearchDelimiter.None)
            {
                parameters.Add(parameterName, SqlParameter(parameter, search));
                return " AND " + SqlUnaccent(columnName, parameterName, search);
            }

            var parameterNames = new List<string>();
            var values = parameter.Split(',');
            var sql = " AND (";
            var op = search.TextFieldDelimiterType == TextSearchDelimiter.Or ? " OR " : " ? ";

            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i];
                var parameterNameX = parameterName + i;

                parameters.Add(parameterNameX, SqlParameter(value, search));
                sql += (i>0? op : "") + SqlUnaccent(columnName, parameterNameX, search);
            }
            sql += ")";

            return sql;
        }

        public string GetSqlAndClause(int? parameter, string parameterName, DynamicParameters parameters, string columnName)
        {
            if (!parameter.HasValue)
                return string.Empty;

            parameters.Add(parameterName, parameter.Value);
            return " AND " + columnName + " = @" + parameterName + " ";
        }

        public string GetSqlAndClause(long? parameter, string parameterName, DynamicParameters parameters, string columnName)
        {
            if (!parameter.HasValue)
                return string.Empty;

            parameters.Add(parameterName, parameter.Value);
            return " AND " + columnName + " = @" + parameterName + " ";
        }

        public string GetSqlWhereClauseForSearchActive(_BaseSearch search, string tableAlias = "")
        {
            tableAlias = string.IsNullOrWhiteSpace(tableAlias) ? "" : tableAlias + ".";
            var sql = "";
            if (search.IncludeActive && !search.IncludeInActive)
            {
                sql += " AND " + tableAlias + "isActive = TRUE ";
            }
            if (!search.IncludeActive && search.IncludeInActive)
            {
                sql += " AND " + tableAlias + "isActive = FALSE ";
            }
            return sql;
        }

        public string GetSqlLimitClauseForSearch(_BaseSearch search)
        {
            var sql = "";
            if (search.MaxRecordsReturned > 0)
            {
                sql += " LIMIT " + search.MaxRecordsReturned;
            }
            return sql;
        }

        public string SqlParameter(string value, _BaseSearch search)
        {
            switch (search.TextFieldSearchType)
            {
                case TextSearchCompare.Start:
                    return $"{value}%";
                case TextSearchCompare.Contains:
                    return $"%{value}%";
                default:
                    return value;
            }
        }

        public string SqlUnaccent(string column, string parameter, _BaseSearch search)
        {
            if (search.IsTextFieldSearchUnaccent)
                return " immutable_unaccent(lower(" + column + ")) LIKE immutable_unaccent(lower(@" + parameter + ")) ";
            
            return " lower(" + column + ") LIKE lower(@" + parameter + ") ";
        }

        public long GetTempId()
        {
            return _tempIdService.GetTempId();
        }

        public static void CopyProperties<TSource, TDestination>(TSource source, TDestination destination)
        {
            BaseService.CopyProperties(source, destination);
        }

    }

    public class VersionInfo : VersionI
    {
        public string? Code { get; set; }
        public int Version { get; set; }
        public DateTimeOffset Updated { get; set; }
    }

}
