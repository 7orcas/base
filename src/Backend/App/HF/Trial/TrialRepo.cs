
using Backend.Data;
using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.App.HF.Trial
{
    /// <summary>
    /// Manage trial database activities
    /// </summary>
    /// <author>John Stewart</author>
    /// <created>Nov 2026</created>
    /// <license>**Licence**</license>
    public class TrialRepo : BaseRepo, TrialRepoI
    {
        private readonly AppDbContext _context;

        public TrialRepo(AppDbContext context,
            IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
            _context = context;
        }

        /// <summary>
        /// Return a list of trials
        /// </summary>
        /// <param name="session"></param>
        /// <param name="search"></param>
        /// <returns></returns>
        public async Task<List<TrialEnt>> GetList(SessionEntHF session, TrialSearch search)
        {
            var parameters = new DynamicParameters();
            var includeCode = !string.IsNullOrWhiteSpace(search.Code);

            var sql = "SELECT DISTINCT r.id, r.status, r.code, r.descr AS Description, r.updated, r.version, r.isactive," +
                            "r.started, r.finished, r.trialcount, r.encoded " +
                       "FROM hf.trial AS r " +
                       "WHERE r.trialgroupid = @TrailGroupId ";

            sql += GetSqlAndClause(search.TrailGroupId, "TrailGroupId", parameters, "r.trialgroupid");

            if (includeCode)
                sql += GetSqlAndClause(search.Code, "Code", parameters, "r.code", search);

            sql += " ORDER BY code";
            return await GetList<TrialEnt>(sql, parameters);
        }

        /// <summary>
        /// Return a count of trials for a group
        /// </summary>
        /// <param name="session"></param>
        /// <param name="search"></param>
        /// <returns></returns>
        public async Task<int> GetCount(SessionEntHF session, long trialGroupId, int? status)
        {
            var sql = "SELECT COUNT(*) FROM hf.trial AS r " +
                       "WHERE r.trialgroupid = " + trialGroupId;

            if (status.HasValue)
                sql += " AND r.status = " + status.Value;

            try
            {
                using var conn = Sql.GetConnection();
                var result = await conn.QuerySingleAsync<int>(sql);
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


        /// <summary>
        /// Return the specific trial for the passed in id
        /// </summary>
        /// <param name="trialId"></param>
        /// <returns></returns>
        public async Task<TrialEnt?> GetById(long trialId)
        {
            try
            {
                var trial = await _context.Trials
                    .Include(r => r.Trials)
                    .FirstOrDefaultAsync(r => r.Id == trialId);
                trial.Decode();
                return trial;
            }
            catch (Exception ex)
            {
                _log.Error($"Error retrieving trial with ID {trialId}", ex);
                return null;
            }
        }

        /// <summary>
        /// Return the specific trial for the passed in code / orgNr
        /// </summary>
        /// <param name="trialId"></param>
        /// <returns></returns>
        public async Task<TrialEnt?> GetByCode(string code, int orgNr)
        {
            try
            {
                return await _context.Trials
                    .FirstOrDefaultAsync(x => x.Code == code && x.OrgNr == orgNr);
            }
            catch (Exception ex)
            {
                _log.Error($"Error retrieving trial with Code {code} and OrgNr {orgNr}", ex);
                return null;
            }
        }

        /// <summary>
        /// Update, create or delete a Trial
        /// </summary>
        /// <param name="session"></param>
        /// <param name="trial"></param>
        /// <param name="dto"></param>
        /// <returns></returns>
        public async Task<TrialEnt> Update(SessionEntHF session, TrialEnt trial, TrialDto dto)
        {
            try
            {
                if (dto.IsDelete)
                {
                    _context.Trials.Remove(trial);
                    await _context.SaveChangesAsync();
                    return null;
                }

                trial.Code = dto.Code;
                trial.Description = dto.Description;
                trial.Status = dto.Status;
                VersionIncrement(trial);

                trial.Encode();

                if (dto.IsNew())
                    _context.Trials.Add(trial);
                
                await _context.SaveChangesAsync();
                return trial;
            }
            catch
            {
                _log.Error($"Error updating trial with ID {trial.Id}");
                throw;
            }
        }

        /// <summary>
        /// Update an existing Trial
        /// </summary>
        /// <param name="session"></param>
        /// <param name="trial"></param>
        /// <returns></returns>
        public async Task<TrialEnt> Update(SessionEntHF session, TrialEnt trial)
        {
            try
            {
                VersionIncrement(trial);
                trial.Encode();
                if (trial.IsNew())
                {
                    trial.Id = 0;
                    _context.Trials.Add(trial);
                }
                await _context.SaveChangesAsync();
                return trial;
            }
            catch
            {
                _log.Error($"Error updating trial with ID {trial.Id}");
                throw;
            }
        }

        /// <summary>
        /// Update, create or delete a Trial
        /// </summary>
        /// <param name="session"></param>
        /// <param name="trial"></param>
        /// <param name="dto"></param>
        /// <returns></returns>
        public async Task UpdateStatus(SessionEntHF session, long trialId, int status)
        {
            var trial = await GetById(trialId);
            if (trial == null)
            {
                _log.Error($"Trial not found with ID {trialId}, update status: {status}"); 
                throw new InvalidOperationException(session.GetLabel("TrialEr1", "Trial not found"));
            }

            trial.Status = status;
            VersionIncrement(trial);
            await _context.SaveChangesAsync();
        }

    }
}
