using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CustomLinqProvider.EntitySet
{
    public class SqlExpressionVisitor : ExpressionVisitor
    {
        public string Sql { get; private set; }
        private string _selectColumns = "*";
        private string _tableName;

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.Name == "Where")
            {
                Visit(node.Arguments[0]); // Visit source

                var lambda = (LambdaExpression) StripQuotes(node.Arguments[1]);
                
                var condition = VisitPredicate(lambda.Body);
                
                Sql += $" WHERE {condition}";

                return node;
            }

            return base.VisitMethodCall(node);
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            var elementType = node.Type.GetGenericArguments()[0];

            var tableAttr = elementType.GetCustomAttributes(typeof(TableAttribute), inherit: true)
                                       .FirstOrDefault() as TableAttribute;

            // Use the attribute value if present, otherwise fallback to class name
            _tableName = tableAttr?.Name ?? elementType.Name;

            Sql = $"SELECT {_selectColumns} FROM {_tableName}";
            return node;
        }

        private string GetColumns(Expression expr)
        {
            if (expr is NewExpression newExpr)
            {
                return string.Join(", ", newExpr.Members.Select(m => m.Name));
            }
            else if (expr is MemberExpression member)
            {
                return member.Member.Name;
            }

            return "*";
        }

        private static Expression StripQuotes(Expression e)
        {
            while (e.NodeType == ExpressionType.Quote)
                e = ((UnaryExpression)e).Operand;
            return e;
        }


        private string VisitPredicate(Expression expr)
        {
            if (expr is BinaryExpression binary)
            {
                var left = VisitPredicate(binary.Left);
                var right = VisitPredicate(binary.Right);

                string op = binary.NodeType switch
                {
                    ExpressionType.Equal => "=",
                    ExpressionType.GreaterThan => ">",
                    ExpressionType.LessThan => "<",
                    ExpressionType.AndAlso => "AND",
                    _ => throw new NotSupportedException($"Operator {binary.NodeType} not supported")
                };

                return binary.NodeType == ExpressionType.AndAlso
                    ? $"({left} {op} {right})"
                    : $"{left} {op} {right}";
            }
            else if (expr is MemberExpression member)
            {
                // Check if it is a captured variable (closure)
                if (member.Expression is ConstantExpression constantExpr)
                {
                    var container = constantExpr.Value;
                    var value = member.Member switch
                    {
                        System.Reflection.FieldInfo fi => fi.GetValue(container),
                        System.Reflection.PropertyInfo pi => pi.GetValue(container),
                        _ => throw new NotSupportedException($"Member type {member.Member.MemberType} not supported")
                    };
                    return value is string ? $"'{value}'" : value.ToString();
                }

                // Otherwise it's a table column
                return member.Member.Name;
            }
            else if (expr is ConstantExpression constant)
            {
                return constant.Value is string ? $"'{constant.Value}'" : constant.Value.ToString();
            }
            else if (expr is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
            {
                // Handle conversions like int -> float
                return VisitPredicate(unary.Operand);
            }
            else
            {
                throw new NotSupportedException($"Expression type {expr.NodeType} not supported");
            }
        }

    }
}
