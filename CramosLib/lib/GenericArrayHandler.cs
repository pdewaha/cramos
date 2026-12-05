using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Cramos
{
    public class GenericArrayHandler : SqlMapper.ITypeHandler
    {
        public void SetValue(IDbDataParameter parameter, object value)
        {
            parameter.Value = null;
        }

        public object Parse(Type destinationType, object value)
        {
            return value == null;
        }
    }
}
