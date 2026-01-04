using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CustomLinqProvider.EntitySet
{

    public class EntitySetQueryProvider : IQueryProvider
    {
        private readonly string _connectionString;

        public EntitySetQueryProvider(string connectionString)
        {
            _connectionString = connectionString;
        }

        public IQueryable CreateQuery(Expression expression)
        {
            var elementType = expression.Type.GetGenericArguments()[0];
            var queryableType = typeof(EntitySet<>).MakeGenericType(elementType);
            return (IQueryable)Activator.CreateInstance(queryableType, this, expression);
        }

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
        {
            return new EntitySet<TElement>(this, expression);
        }

        public object Execute(Expression expression)
        {
            return Execute<object>(expression);
        }

        public TResult Execute<TResult>(Expression expression)
        {
            string sql = TranslateExpressionToSql(expression);

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(sql, connection);
            connection.Open();
            using var reader = command.ExecuteReader();

            return (TResult)MapReaderToObjects<TResult>(reader);
        }

        private string TranslateExpressionToSql(Expression expression)
        {
            var visitor = new SqlExpressionVisitor();
            visitor.Visit(expression);
            
            return visitor.Sql;
        }

        private object MapReaderToObjects<TResult>(SqlDataReader reader)
        {
            var listType = typeof(TResult).GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(listType));

            while (reader.Read())
            {
                var item = Activator.CreateInstance(listType);

                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var prop = listType.GetProperty(reader.GetName(i));
                    if (prop != null && reader[i] != DBNull.Value)
                        prop.SetValue(item, reader[i]);
                }
                
                list.Add(item);
            }

            return list;
        }
    }
}
