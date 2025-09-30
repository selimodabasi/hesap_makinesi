using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hesap_Makinesi
{
    public class ExpressionParser
    {
        private string _s;
        private int _i;
        private double _ans;

        public double Evaluate(string expr, double ans = 0.0)
        {
            if (expr == null) throw new ArgumentNullException(nameof(expr));
            _s = expr.Trim();
            _i = 0;
            _ans = ans;
            var val = ParseExpression();
            SkipSpaces();
            if (!IsEnd()) throw new Exception("Beklenmeyen karakter: " + Peek());
            return val;
        }

        private void SkipSpaces() { while (!IsEnd() && char.IsWhiteSpace(Peek())) _i++; }
        private bool IsEnd() => _i >= _s.Length;
        private char Peek() => IsEnd() ? '\0' : _s[_i];
        private char Next() => IsEnd() ? '\0' : _s[_i++];

        // E -> T { (+|-) T }
        private double ParseExpression()
        {
            double val = ParseTerm();
            while (true)
            {
                SkipSpaces();
                if (Match('+')) { double r = ParseTerm(); val += r; continue; }
                if (Match('-')) { double r = ParseTerm(); val -= r; continue; }
                break;
            }
            return val;
        }

        // T -> F { (*|/) F }
        private double ParseTerm()
        {
            double val = ParseFactor();
            while (true)
            {
                SkipSpaces();
                if (Match('*')) { double r = ParseFactor(); val *= r; continue; }
                if (Match('/')) { double r = ParseFactor(); val /= r; continue; }
                break;
            }
            return val;
        }

        // F -> unary ( ^ F )?
        private double ParseFactor()
        {
            SkipSpaces();
            bool unaryMinus = false;
            if (Match('+')) { }
            else if (Match('-')) unaryMinus = true;

            double baseVal = ParsePrimary();
            if (unaryMinus) baseVal = -baseVal;

            SkipSpaces();
            if (Match('^'))
            {
                double exponent = ParseFactor(); // right-assoc
                baseVal = Math.Pow(baseVal, exponent);
            }
            return baseVal;
        }

        // Primary: number | identifier | func(args) | (expr)
        private double ParsePrimary()
        {
            SkipSpaces();
            char c = Peek();
            if (c == '(')
            {
                Next(); // (
                double inner = ParseExpression();
                SkipSpaces();
                if (!Match(')')) throw new Exception("')' bekleniyor");
                return inner;
            }

            if (char.IsDigit(c) || c == '.')
            {
                return ParseNumber();
            }

            if (IsIdentifierStart(c))
            {
                string id = ParseIdentifier();
                SkipSpaces();
                // function call
                if (Peek() == '(')
                {
                    Next(); // '('
                    var args = new List<double>();
                    if (Peek() != ')')
                    {
                        while (true)
                        {
                            double a = ParseExpression();
                            args.Add(a);
                            SkipSpaces();
                            if (Match(',')) continue;
                            break;
                        }
                    }
                    if (!Match(')')) throw new Exception("')' bekleniyor (fonksiyon çağrısı)");
                    return EvalFunction(id, args);
                }
                else
                {
                    // variable or constant
                    return EvalVariableOrConstant(id);
                }
            }

            throw new Exception("Geçersiz ifade başı: " + c);
        }

        private bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';
        private string ParseIdentifier()
        {
            var sb = new StringBuilder();
            while (!IsEnd() && (char.IsLetterOrDigit(Peek()) || Peek() == '_'))
            {
                sb.Append(Next());
            }
            return sb.ToString();
        }

        private double ParseNumber()
        {
            SkipSpaces();
            int start = _i;
            while (!IsEnd() && (char.IsDigit(Peek()) || Peek() == '.')) Next();
            string tok = _s.Substring(start, _i - start);
            if (!double.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                throw new Exception("Sayı çözümlenemedi: " + tok);
            return v;
        }

        private bool Match(char c)
        {
            SkipSpaces();
            if (!IsEnd() && Peek() == c) { _i++; return true; }
            return false;
        }

        private double EvalVariableOrConstant(string id)
        {
            switch (id.ToLowerInvariant())
            {
                case "x": return throw new Exception("x değişkeni runtime için placeholder. Bu parser'ta x kullanımı Evaluate fonksiyonunun içinden yapılmalıdır.");
                case "pi": return Math.PI;
                case "e": return Math.E;
                case "ans": return _ans;
                default:
                    throw new Exception("Bilinmeyen değişken veya kullanım: " + id);
            }
        }

        private double EvalFunction(string id, List<double> args)
        {
            string key = id.ToLowerInvariant();
            if (key == "sin") return Math.Sin(args[0]);
            if (key == "cos") return Math.Cos(args[0]);
            if (key == "tan") return Math.Tan(args[0]);
            if (key == "asin") return Math.Asin(args[0]);
            if (key == "acos") return Math.Acos(args[0]);
            if (key == "atan") return Math.Atan(args[0]);
            if (key == "sqrt") return Math.Sqrt(args[0]);
            if (key == "abs") return Math.Abs(args[0]);
            if (key == "exp") return Math.Exp(args[0]);
            if (key == "ln") return Math.Log(args[0]); // natural log
            if (key == "log10") return Math.Log10(args[0]);
            if (key == "pow") return Math.Pow(args[0], args[1]);
            if (key == "min") return Math.Min(args[0], args[1]);
            if (key == "max") return Math.Max(args[0], args[1]);
            throw new Exception("Bilinmeyen fonksiyon: " + id);
        }
    }
}
