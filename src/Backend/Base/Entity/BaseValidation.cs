using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Superpower.Model;
using System.Net.Mail;
using System.Reflection;
using GC = Backend.GlobalConstants;

namespace Backend.Base.Entity
{
    public abstract class BaseValidation <T> where T : _BaseDto
    {
        protected SessionEnt session;
        protected OrgEnt org;
        protected Dictionary<string, string> labels;
        protected List<Info> validations;
        protected List<ValidationMessageDto> messages;

        protected string mandatory;
        protected string maxLengthEx;
        protected string maxValueEx;
        protected string minValueEx;
        protected string noPerm;
        protected string unique;

        public BaseValidation (SessionEnt session)
        {
            this.session = session;
            this.org = session.Org;
            this.labels = session.Labels;

            mandatory = GetLabel("InvF", "Field can't be empty");
            maxLengthEx = GetLabel("InvL", "Field exceeds maximum length"); //has (%%) appended
            maxValueEx = GetLabel("MaxV", "Maximum value exceeded"); //has (%%) appended
            minValueEx = GetLabel("MinV", "Minimum value exceeded"); //has (%%) appended
            noPerm = GetLabel("PermNoC", "No Permission to change");
            unique = GetLabel("InvU", "Field must be unique");

            Configure();
        }

        protected abstract void Configure();

        public Info Add(string name, string label)
        {
            if (validations == null)
                validations = new List<Info>();

            var info = new Info()
            {
                Name = name,
                Label = GetLabel(label, label)
            };
            validations.Add(info);
            return info;
        }

        public async Task<ValidationDto?> Validate(T dto)
        {
            return await Validate(dto, null);
        }

        public async Task<ValidationDto?> Validate(T dto, T? currentDto)
        {
            if (validations == null)
                throw new Exception("Validations are null");

            messages = null;
            await ValidateInternal(dto, currentDto);

            if (messages != null)
            {
                return new ValidationDto
                {
                    Id = dto.Id,
                    Messages = messages,
                };
            }

            return null;
        }

        //Assumes nested properties are unique in the object graph.
        //If there are multiple properties with the same name, it will return the first one found.
        //If not unique the validation name should be the full path to the property, e.g. "trialRunConfigDto.MaxTrials"
        private static PropertyInfo? GetNestedProperty(Type type, string propertyName)
        {

            // Handle collections
            if (type.IsGenericType &&
                typeof(System.Collections.IEnumerable).IsAssignableFrom(type))
            {
                var elementType = type.GetGenericArguments()[0];
                return GetNestedProperty(elementType, propertyName);
            }

            // Direct match
            var prop = type.GetProperty(propertyName);
            if (prop != null)
                return prop;

            // Search child objects
            foreach (var p in type.GetProperties())
            {
                if (p.PropertyType.IsClass &&
                    p.PropertyType != typeof(string))
                {
                    prop = GetNestedProperty(p.PropertyType, propertyName);
                    if (prop != null)
                        return prop;
                }
            }

            return null;
        }

        private static object? GetNestedValue(object? obj, string propertyName)
        {
            if (obj == null)
                return null;

            // Handle collections
            if (obj is System.Collections.IEnumerable collection && obj is not string)
            {
                foreach (var item in collection)
                {
                    var value = GetNestedValue(item, propertyName);

                    if (value != null)
                        return value;
                }

                return null;
            }

            // Direct match
            var property = obj.GetType().GetProperty(propertyName);
            if (property != null)
                return property.GetValue(obj);

            // Search child objects
            foreach (var prop in obj.GetType().GetProperties())
            {
                if (prop.PropertyType == typeof(string))
                    continue;

                // Skip primitive/value types
                if (prop.PropertyType.IsPrimitive ||
                    prop.PropertyType.IsEnum ||
                    prop.PropertyType.IsValueType)
                    continue;

                var child = prop.GetValue(obj);
                var value = GetNestedValue(child, propertyName);

                if (value != null)
                    return value;
            }

            return null;
        }


        private async Task ValidateInternal(T dto, T? currentDto)
        {
            foreach (var info in validations)
            {
                var property = GetNestedProperty(typeof(T), info.Name);

                if (property == null)
                    throw new Exception("Validation name is null:" + info.Name);

                var value = GetNestedValue(dto, info.Name);
                var valueS = null as string;
                int? valueI = null;

                if (property.PropertyType == typeof(string))
                    valueS = (string) value;
                if (property.PropertyType == typeof(int))
                    valueI = (int)value;


                //Required field
                if (info.IsRequired 
                    && (value == null
                    || (property.PropertyType == typeof(string) && string.IsNullOrEmpty (valueS))))
                    AddMessage(info.Label, mandatory);

                //Required new field
                if (info.IsRequiredNew
                    && dto.IsNew()
                    && (value == null
                    || (property.PropertyType == typeof(string) && string.IsNullOrEmpty(valueS))))
                    AddMessage(info.Label, mandatory);

                //Is service only
                if (info.IsServiceOnly
                    && !session.IsService
                    && value != null
                    && currentDto != null)
                {
                    var valueX = property.GetValue(currentDto);
                    if (valueX == null || !value.Equals(valueX))
                        AddMessage(info.Label, noPerm);
                }
                    

                //Max Length Exceeded
                if (info.MaxLength != null
                    && info.MaxLength > 0 
                    && value != null
                    && property.PropertyType == typeof(string)
                    && ((string)value).Length > info.MaxLength)
                {
                    var m = maxLengthEx.Replace(GC.LabelParameterPrefix, info.MaxLength.ToString());
                    AddMessage(info.Label, m);
                }

                //Max Value Exceeded
                if (info.MaxValue != null
                    && valueI != null
                    && valueI > info.MaxValue)
                {
                    var m = maxValueEx.Replace(GC.LabelParameterPrefix, info.MaxValue.ToString());
                    AddMessage(info.Label, m);
                }

                //Min Value Exceeded
                if (info.MinValue != null
                    && valueI != null
                    && valueI < info.MinValue)
                {
                    var m = minValueEx.Replace(GC.LabelParameterPrefix, info.MinValue.ToString());
                    AddMessage(info.Label, m);
                }


                if (info.IsUniqueOrg
                    && dto.IsNew()
                    && !dto.IsDelete)
                {
                    var isUnique = await IsUniqueOrg(dto, info.Name, value);
                    if (!isUnique)
                        AddMessage(info.Label, unique);
                }

                //Call back
                info.Callback?.Invoke(dto);
            }
        }

        public DefinitionDto GetDefinition()
        {
            if (validations == null)
                throw new Exception("Validations are null");


            var dto = new DefinitionDto()
            {
                Fields = new List<FieldDto>()
            };

            foreach (var info in validations)
            {
                dto.Fields.Add(new FieldDto() {
                    Name = info.Name,
                    MaxLength = info.MaxLength,
                    MinValue = info.MinValue,
                    MaxValue = info.MaxValue,
                    IsRequired = info.IsRequired,
                    IsRequiredNew = info.IsRequiredNew,
                    IsServiceOnly = info.IsServiceOnly
                });
            }
            return dto;
        }



        protected ValidationMessageDto AddMessage(string label, string message)
        {
            return AddMessage(label, message, false);
        }

        protected ValidationMessageDto AddMessage(string label, string message, bool isWarning)
        {
            if (messages == null)
                messages = new List<ValidationMessageDto>();

            var m = new ValidationMessageDto
            {
                Message = label + ": " + message ,
                IsError = !isWarning,
                IsWarning = isWarning
            };
            messages.Add(m);
            return m;
        }


        protected string GetLabel(string langKey, string nullDefault)
        {
            if (labels != null && labels.ContainsKey(langKey))
                return labels[langKey];
            return nullDefault;
        }

        protected bool IsValidEmail(string email)
        {
            try
            {
                var addr = new MailAddress(email);
                return addr.Address == email;
            }
            catch (ArgumentException ex) 
            {
                return false;
            }
            catch (FormatException ex)
            {
                return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        protected virtual async Task<bool> IsUniqueOrg(T dto, string name, object value)
        {
            return true;
        }


        public class Info
        {
            public string Name { get; set; }
            public string Label { get; set; }
            public int? MaxLength { get; set; } 
            public int? MinValue { get; set; }
            public int? MaxValue { get; set; }
            public bool IsRequired { get; set; } = true;
            public bool IsRequiredNew { get; set; } = false;
            public bool IsServiceOnly { get; set; } = false;
            public bool IsUniqueDb { get; set; } = false;
            public bool IsUniqueOrg { get; set; } = false;
            public object[]? Values { get; set; }
            public Action<T> Callback { get; set; }


            public Info setMaxLength (int l)
            {
                MaxLength = l;
                return this;
            }

            public Info setMinValue(int v)
            {
                MinValue = v;
                return this;
            }

            public Info setMaxValue(int v)
            {
                MaxValue = v;
                return this;
            }

            public Info resetIsRequired()
            {
                IsRequired = false;
                return this;
            }

            public Info setIsServiceOnly()
            {
                IsServiceOnly = true;
                return this;
            }

            public Info setIsRequiredNew()
            {
                IsRequiredNew = true;
                return this;
            }

            public Info setUniqueDb()
            {
                IsUniqueDb = true;
                return this;
            }

            public Info setUniqueOrg()
            {
                IsUniqueOrg = true;
                return this;
            }

            public Info setCallBack(Action<T> callback)
            {
                Callback = callback;
                return this;
            }
        }

    }
}
