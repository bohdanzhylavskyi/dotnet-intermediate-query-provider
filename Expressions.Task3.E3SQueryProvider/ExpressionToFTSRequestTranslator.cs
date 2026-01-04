using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;

namespace Expressions.Task3.E3SQueryProvider
{
    public class ExpressionToFtsRequestTranslator : ExpressionVisitor
    {
        readonly StringBuilder _resultStringBuilder;

        public ExpressionToFtsRequestTranslator()
        {
            _resultStringBuilder = new StringBuilder();
        }

        public string Translate(Expression exp)
        {
            Visit(exp);

            return _resultStringBuilder.ToString();
        }

        #region protected methods

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType == typeof(Queryable)
                && node.Method.Name == "Where")
            {
                var predicate = node.Arguments[1];
                Visit(predicate);

                return node;
            }

            var stringMethods = new Dictionary<string, (string prefix, string suffix)>
            {
                { "Equals", ("(", ")") },
                { "StartsWith", ("(", "*)") },
                { "EndsWith", ("(*", ")") },
                { "Contains", ("(*", "*)") }
            };

            if (stringMethods.TryGetValue(node.Method.Name, out var pattern))
            {
                Visit(node.Object);
                _resultStringBuilder.Append(pattern.prefix);
                Visit(node.Arguments[0]);
                _resultStringBuilder.Append(pattern.suffix);

                return node;
            }

            return base.VisitMethodCall(node);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            switch (node.NodeType)
            {
                case ExpressionType.Equal:
                    ProcessBinaryExpressionOperands(node, out var memberNode, out var constantNode);

                    Visit(memberNode);
                    _resultStringBuilder.Append("(");
                    Visit(constantNode);
                    _resultStringBuilder.Append(")");
                    break;

                default:
                    throw new NotSupportedException($"Operation '{node.NodeType}' is not supported");
            };

            return node;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            _resultStringBuilder.Append(node.Member.Name).Append(":");

            return base.VisitMember(node);
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            _resultStringBuilder.Append(node.Value);

            return node;
        }

        #endregion

        private void ProcessBinaryExpressionOperands(BinaryExpression node, out MemberExpression member, out ConstantExpression constant)
        {
            member = null;
            constant = null;

            if (node.Left is MemberExpression leftMember &&
                node.Right is ConstantExpression rightConstant)
            {
                member = leftMember;
                constant = rightConstant;
                return;
            }

            if (node.Left is ConstantExpression leftConstant &&
                node.Right is MemberExpression rightMember)
            {
                member = rightMember;
                constant = leftConstant;
                return;
            }

            throw new InvalidOperationException(
                $"Expected a binary expression with one MemberExpression and one ConstantExpression, " +
                $"but got Left={node.Left.NodeType}, Operator={node.NodeType}, Right={node.Right.NodeType}."
            );
        }
    }
}
