using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ASTSubtreeEquivalence;

public interface IAstNode
{
IAstNode Parent { get; }
IAstNode FirstChild { get; }
IAstNode NextSibling { get; }
IAstNode PrevSibling { get; }

  bool IsWhitespaceOrComment { get; }

  // returns this node’s text (for leaves)
  // or concatenated text of the subtree
  string GetText();
}

public static class AstNodeExtensions
{
    /// <summary>
    /// Checks if two AST nodes are equivalent
    /// ignoring whitespace/comment tokens.
    /// </summary>
    public static bool IsEquivalentTo(this IAstNode node, IAstNode other)
    {
        if (ReferenceEquals(node, other))
            return true;
        if (node is null || other is null)
            return false;

        using var e1 = EnumerateMeaningfulTokens(node).GetEnumerator();
        using var e2 = EnumerateMeaningfulTokens(other).GetEnumerator();

        while (true)
        {
            var m1 = e1.MoveNext();
            var m2 = e2.MoveNext();

            if (!m1 || !m2)
            {
                return m1 == m2;
            }

           
            if (!string.Equals(
                  e1.Current.GetText(),
                  e2.Current.GetText(),
                  StringComparison.Ordinal))
            {
                return false;
            }
        }
    }

    private static IEnumerable<IAstNode> EnumerateMeaningfulTokens(IAstNode root)
    {
        if (root == null)
            yield break;

        if (root.FirstChild == null)
        {
            if (!root.IsWhitespaceOrComment)
                yield return root;
            yield break;
        }

        for (var child = root.FirstChild; child != null; child = child.NextSibling)
        {
            foreach (var token in EnumerateMeaningfulTokens(child))
                yield return token;
        }
    }
}