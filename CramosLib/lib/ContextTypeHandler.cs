using Dapper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class ContextTypeHandler<T> : SqlMapper.ITypeHandler where T : class,  new()
    {
        public void SetValue(IDbDataParameter parameter, object value)
        {
            parameter.Value = value == null ? null : JsonConvert.SerializeObject((value as T));
        }

        public object Parse(Type destinationType, object value)
        {
            if (value == null)
                return null;

            var result = JsonConvert.DeserializeObject<T>(value as string);

            return result;
        }
    }
}
