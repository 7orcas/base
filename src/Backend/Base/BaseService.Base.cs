using Npgsql;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using GC = Backend.GlobalConstants;

namespace Backend.Base;

public abstract class BaseService : SqlUtils
{
    protected readonly Serilog.ILogger _log;
    public AuditServiceI _auditService;
    public TempIdServiceI _tempIdService;

    public BaseService(IServiceProvider serviceProvider) 
    { 
        _log = Log.Logger;

        //for testing
        //if (serviceProvider == null) 
        //    return;

        // Create a scoped service provider
        using var scope = serviceProvider.CreateScope();
        _auditService = scope.ServiceProvider.GetRequiredService<AuditServiceI>();
        _tempIdService = scope.ServiceProvider.GetRequiredService<TempIdServiceI>();
    }

    //public T ReadBaseEntity<T>(NpgsqlDataReader r) where T : BaseEntity<T>, new()
    //{
    //    var entity = new T();
    //    entity.OrgNr = GetOrgNr(r);
    //    entity.Id = GetId(r);
    //    entity.Code = GetCode(r);
    //    entity.Description = GetDescription(r);
    //    entity.Encoded = GetEncoded(r);
    //    //entity.Encoded = (string)r["Encoded"]; // Force Error, testing
    //    entity.Timestamp = GetUpdated(r);
    //    entity.Version = GetVersion(r);
    //    entity.IsActive = IsActive(r);

    //    return entity;
    //}

    public void TestDelaySeconds (int seconds)
    {
        System.Threading.Thread.Sleep(seconds * 1000); 
    }

    protected string Update<E> (BaseEntity<E> ent)
    {
        return Update("orgNr", ent.OrgNr) + 
            Update("code", ent.Code) + 
            Update("descr", ent.Description) + 
            Update("encoded", ent.Encoded) + 
            Update("updated", DateTimeOffset.Now) +
            NoComma(Update("isActive", ent.IsActive));
    }

    protected string Insert<E>(BaseEntity<E> ent)
    {
        string? e = null;
        if (ent is BaseEncode be)
            e = be.Encoded;
        
        return "(orgNr," +
            "code," +
            (ent.Description != null? "descr," : "") +
            (e != null ? "encoded," : "") +
            "updated," +
            "isActive) " +

            "VALUES (" +
            ent.OrgNr + "," +
            "'" + ent.Code + "'," +
            (ent.Description != null ? "'" + ent.Description + "'," : "") +
            (e != null ? "'" + e + "'," : "") +
            "'" + DateTime.Now.ToString(GC.DateTimeFormat) + "'," +
            (ent.IsActive?"true":"false") +
            ")";
    }

    protected string GetLabel(string langKey, Dictionary<string, string> labels) => GetLabel(langKey, langKey, labels);
    
    protected string GetLabel(string langKey, string nullDefault, Dictionary<string, string> labels)
    {
        if (labels.ContainsKey(langKey))
            return labels[langKey];
        return nullDefault;
    }

    protected string ReplaceLabelParameter(string label, string parameter1)
    {
        if (string.IsNullOrEmpty(label))
            return label;
        if (label.Contains(GC.LabelParameterPrefix))
            return label.Replace(GC.LabelParameterPrefix, parameter1);
        return label;
    }

    public bool IsEmailValid(string email)
    {
        var validator = new EmailAddressAttribute();
        return validator.IsValid(email);
    }

    public DateTimeOffset Now () => DateTimeOffset.Now;

    public bool CompareNotNull (string? value1, string? value2)
    {
        return !string.IsNullOrEmpty(value1) && 
            !string.IsNullOrEmpty(value2) && 
            value1.Equals(value2);
    }

    public long GetTempId()
    {
        return _tempIdService.GetTempId();
    }

    public string AppendAuditCode (_BaseDto dto)
    {
        if (dto.IsNew())
            return " " + GC.Audit_New;
        return AppendAuditCodeActive(dto.IsActive);
    }

    public string AppendAuditCodeActive(bool active)
    {
        return " " + (active ? GC.Audit_Active : GC.Audit_InActive);
    }

    public static void CopyProperties<TSource, TDestination>(TSource source, TDestination destination)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (destination == null) throw new ArgumentNullException(nameof(destination));

        var sourceProperties = typeof(TSource)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance);

        var destinationProperties = typeof(TDestination)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var sourceProperty in sourceProperties)
        {
            if (!sourceProperty.CanRead)
                continue;

            var destinationProperty = destinationProperties
                .FirstOrDefault(p =>
                    p.Name == sourceProperty.Name &&
                    p.CanWrite &&
                    p.PropertyType.IsAssignableFrom(sourceProperty.PropertyType));

            if (destinationProperty == null)
                continue;

            var value = sourceProperty.GetValue(source);
            destinationProperty.SetValue(destination, value);
        }
    }


}
