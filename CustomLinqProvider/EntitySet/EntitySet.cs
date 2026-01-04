using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CustomLinqProvider.EntitySet
{
    public class EntitySet<T> : IQueryable<T>
    {
        public Expression Expression { get; }
        public IQueryProvider Provider { get; }

        public EntitySet(IQueryProvider provider)
        {
            Provider = provider;
            Expression = Expression.Constant(this);
        }

        public EntitySet(IQueryProvider provider, Expression expression)
        {
            Provider = provider;
            Expression = expression ?? throw new ArgumentNullException(nameof(expression));
        }

        public IEnumerator<T> GetEnumerator() => Provider.Execute<IEnumerable<T>>(Expression).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public Type ElementType => typeof(T);
    }
}
