using ASTSubtreeEquivalence;
using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

public class AstNodeExtensionsTests
{
    private class TestAstNode : IAstNode
    {
        private readonly List<TestAstNode> _children = new();
        private readonly string _text;

        public IAstNode Parent { get; private set; }
        public IAstNode FirstChild => _children.Count > 0 ? _children[0] : null;
        public IAstNode NextSibling { get; private set; }
        public IAstNode PrevSibling { get; private set; }
        public bool IsWhitespaceOrComment { get; }

        public TestAstNode(string text, bool isWhitespaceOrComment = false, params TestAstNode[] children)
        {
            _text = text;
            IsWhitespaceOrComment = isWhitespaceOrComment;

            foreach (var child in children)
                AddChild(child);
        }

        private void AddChild(TestAstNode child)
        {
            if (child == null) return;

            child.Parent = this;

            if (_children.Count > 0)
            {
                var prev = _children[^1];
                prev.NextSibling = child;
                child.PrevSibling = prev;
            }

            _children.Add(child);
        }

        public string GetText()
        {
            if (_children.Count == 0)
                return _text ?? string.Empty;

            var sb = new StringBuilder();
            foreach (var child in _children)
                sb.Append(child.GetText());
            return sb.ToString();
        }
    }

    private static TestAstNode Tok(string text) => new(text);
    private static TestAstNode Ws(string text = " ") => new(text, isWhitespaceOrComment: true);
    private static TestAstNode Comment(string text) => new(text, isWhitespaceOrComment: true);
    private static TestAstNode Expr(params TestAstNode[] children) => new(null, false, children);

    [Fact]
    public void Equivalent_SimpleExpression_SameTokens()
    {
        // a + b
        var left = Expr(Tok("a"), Tok("+"), Tok("b"));
        var right = Expr(Tok("a"), Tok("+"), Tok("b"));

        Assert.True(left.IsEquivalentTo(right));
    }

    [Fact]
    public void Equivalent_IgnoresWhitespace()
    {
        // a + b  vs  a   +   b  (z whitespace’ami)
        var left = Expr(Tok("a"), Tok("+"), Tok("b"));
        var right = Expr(Tok("a"), Ws(" "), Ws(" "), Tok("+"), Ws("\n"), Tok("b"));

        Assert.True(left.IsEquivalentTo(right));
    }

    [Fact]
    public void Equivalent_IgnoresComments()
    {
        // a + b  vs  a /*x*/ + b
        var left = Expr(Tok("a"), Tok("+"), Tok("b"));
        var right = Expr(Tok("a"), Comment("/*x*/"), Tok("+"), Tok("b"));

        Assert.True(left.IsEquivalentTo(right));
    }

    [Fact]
    public void NotEquivalent_DifferentOperator()
    {
        // a + b  vs  a - b
        var left = Expr(Tok("a"), Tok("+"), Tok("b"));
        var right = Expr(Tok("a"), Tok("-"), Tok("b"));

        Assert.False(left.IsEquivalentTo(right));
    }

    [Fact]
    public void NotEquivalent_DifferentLengthAfterFilteringTrivia()
    {
        // a + b  vs  a + b + c
        var left = Expr(Tok("a"), Tok("+"), Tok("b"));
        var right = Expr(Tok("a"), Tok("+"), Tok("b"), Tok("+"), Tok("c"));

        Assert.False(left.IsEquivalentTo(right));
    }

    [Fact]
    public void Equivalent_OnlyTriviaOnBothSides()
    {
        var left = Expr(Ws("   "), Comment("/*x*/"));
        var right = Expr(Comment("// test"), Ws("\n"));

        Assert.True(left.IsEquivalentTo(right));
    }

    [Fact]
    public void NullHandling()
    {
        TestAstNode left = null;
        TestAstNode right = null;
        TestAstNode some = Expr(Tok("a"));

        Assert.True(AstNodeExtensions.IsEquivalentTo(left, right)); // null vs null
        Assert.False(AstNodeExtensions.IsEquivalentTo(left, some)); // null vs node
    }
}
