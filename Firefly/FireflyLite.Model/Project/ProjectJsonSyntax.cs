using System;
using System.IO;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 离线 JSON 语法预检。只验证标准词法、结构及有限深度，
    /// 不构造数据树；字段、重复键及领域约束继续由既有编解码器检查。
    /// </summary>
    internal sealed class ProjectJsonSyntax
    {
        /// <summary>已完成严格 UTF-8 解码的有限输入。</summary>
        private readonly string _text;
        /// <summary>允许的最大容器嵌套层数。</summary>
        private readonly int _maxDepth;
        /// <summary>当前字符位置，仅在本次预检使用。</summary>
        private int _index;

        /// <summary>创建独立预检实例。</summary>
        /// <param name="text">有限输入文本。</param>
        /// <param name="maxDepth">最大容器深度。</param>
        private ProjectJsonSyntax(string text, int maxDepth)
        {
            _text = text;
            _maxDepth = maxDepth;
        }

        /// <summary>检查单个 JSON 对象及其全部内容。</summary>
        /// <param name="text">严格解码后的文本。</param>
        /// <param name="maxDepth">最大容器深度。</param>
        internal static void Validate(string text, int maxDepth)
        {
            var parser = new ProjectJsonSyntax(text, maxDepth);
            parser.SkipWhitespace();
            // 只允许一个根对象，根数组及额外内容均拒绝。
            if (parser.Peek() != '{') parser.Fail();
            parser.ReadValue(0);
            parser.SkipWhitespace();
            if (parser._index != text.Length) parser.Fail();
        }

        /// <summary>读取下一个字符，输入结束时返回无效标记。</summary>
        /// <returns>当前字符或结束标记。</returns>
        private char Peek() => _index < _text.Length ? _text[_index] : '\0';

        /// <summary>仅跳过 JSON 允许的四类空白字符。</summary>
        private void SkipWhitespace()
        {
            while (Peek() == ' ' || Peek() == '\t' || Peek() == '\r' || Peek() == '\n') _index++;
        }

        /// <summary>读取必需字符。</summary>
        /// <param name="expected">期望字符。</param>
        private void Expect(char expected)
        {
            if (Peek() != expected) Fail();
            _index++;
        }

        /// <summary>读取一个值，容器递归受固定深度限制。</summary>
        /// <param name="depth">已进入的容器层数。</param>
        private void ReadValue(int depth)
        {
            SkipWhitespace();
            switch (Peek())
            {
                case '{': ReadContainer(depth + 1, true); return;
                case '[': ReadContainer(depth + 1, false); return;
                case '"': ReadString(); return;
                case 't': ReadLiteral("true"); return;
                case 'f': ReadLiteral("false"); return;
                case 'n': ReadLiteral("null"); return;
                default: ReadNumber(); return;
            }
        }

        /// <summary>检查对象或数组的成员分隔及深度。</summary>
        /// <param name="depth">当前容器深度。</param>
        /// <param name="isObject">是否对象。</param>
        private void ReadContainer(int depth, bool isObject)
        {
            if (depth > _maxDepth) Fail();
            Expect(isObject ? '{' : '[');
            char close = isObject ? '}' : ']';
            SkipWhitespace();
            if (Peek() == close) { _index++; return; }

            // 每个逗号后必须有真实成员，不允许尾逗号。
            while (true)
            {
                if (isObject)
                {
                    ReadString();
                    SkipWhitespace();
                    Expect(':');
                }
                ReadValue(depth);
                SkipWhitespace();
                if (Peek() == close) { _index++; return; }
                Expect(',');
                SkipWhitespace();
            }
        }

        /// <summary>检查双引号字符串及转义，不产生解码字符串副本。</summary>
        private void ReadString()
        {
            Expect('"');
            while (_index < _text.Length)
            {
                char ch = _text[_index++];
                if (ch == '"') return;
                if (ch < 0x20) Fail();
                if (ch == '\\')
                {
                    if (_index >= _text.Length) Fail();
                    char escape = _text[_index++];
                    if (escape == 'u')
                    {
                        // 转义代理字符必须成对；拒绝解析器可能替换的非法 Unicode。
                        char unit = ReadHexUnit();
                        if (char.IsHighSurrogate(unit))
                        {
                            Expect('\\');
                            Expect('u');
                            if (!char.IsLowSurrogate(ReadHexUnit())) Fail();
                        }
                        else if (char.IsLowSurrogate(unit)) Fail();
                    }
                    else if ("\"\\/bfnrt".IndexOf(escape) < 0) Fail();
                }
                else if (char.IsHighSurrogate(ch))
                {
                    if (_index >= _text.Length || !char.IsLowSurrogate(_text[_index])) Fail();
                    _index++;
                }
                else if (char.IsLowSurrogate(ch)) Fail();
            }
            Fail();
        }

        /// <summary>读取四位 ASCII 十六进制转义。</summary>
        /// <returns>UTF-16 代码单元。</returns>
        private char ReadHexUnit()
        {
            int value = 0;
            for (int i = 0; i < 4; i++)
            {
                char ch = Peek();
                int digit = ch >= '0' && ch <= '9' ? ch - '0' :
                    ch >= 'a' && ch <= 'f' ? ch - 'a' + 10 :
                    ch >= 'A' && ch <= 'F' ? ch - 'A' + 10 : -1;
                if (digit < 0) Fail();
                _index++;
                value = value * 16 + digit;
            }
            return (char)value;
        }

        /// <summary>检查标准 JSON 数字形式，不做数值转换。</summary>
        private void ReadNumber()
        {
            // 1、整数部分必需，禁止前导加号、前导零和非标准数字。
            if (Peek() == '-') _index++;
            if (Peek() == '0') _index++;
            else
            {
                if (Peek() < '1' || Peek() > '9') Fail();
                ReadDigits();
            }
            // 2、小数及指数如存在，均要求完整数字部分。
            if (Peek() == '.') { _index++; ReadDigits(); }
            if (Peek() == 'e' || Peek() == 'E')
            {
                _index++;
                if (Peek() == '+' || Peek() == '-') _index++;
                ReadDigits();
            }
        }

        /// <summary>读取至少一个 ASCII 数字。</summary>
        private void ReadDigits()
        {
            if (Peek() < '0' || Peek() > '9') Fail();
            while (Peek() >= '0' && Peek() <= '9') _index++;
        }

        /// <summary>检查准确的布尔或空值字面量。</summary>
        /// <param name="literal">期望字面量。</param>
        private void ReadLiteral(string literal)
        {
            foreach (char ch in literal) Expect(ch);
        }

        /// <summary>拒绝非标准语法，不输出原始文档内容。</summary>
        private void Fail()
        {
            throw new InvalidDataException("工程 JSON 语法或嵌套深度无效。位置：" + _index);
        }
    }
}
