'
' StringType.vb
'
' Author:
'   Miguel de Icaza (miguel@novell.com)
'   Mizrahi Rafael (rafim@mainsoft.com)
'   Boris Kirzner (borisk@mainsoft.com)
'

'
' Copyright (C) 2002-2006 Mainsoft Corporation.
' Copyright (C) 2004-2006 Novell, Inc (http://www.novell.com)
'
' Permission is hereby granted, free of charge, to any person obtaining
' a copy of this software and associated documentation files (the
' "Software"), to deal in the Software without restriction, including
' without limitation the rights to use, copy, modify, merge, publish,
' distribute, sublicense, and/or sell copies of the Software, and to
' permit persons to whom the Software is furnished to do so, subject to
' the following conditions:
' 
' The above copyright notice and this permission notice shall be
' included in all copies or substantial portions of the Software.
' 
' THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
' EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
' MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
' NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
' LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
' OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
' WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.


'
' Based on the requirements to run the tests in mbas/Test/tests/expressions
'
'

Imports System
Imports System.Text
Imports System.Collections.Generic

Namespace Microsoft.VisualBasic.CompilerServices
    <System.ComponentModel.EditorBrowsable(ComponentModel.EditorBrowsableState.Never)> _
    Public NotInheritable Class StringType

        Private Sub New()
            'Nobody should see constructor
        End Sub

        Public Shared Function FromBoolean(ByVal Value As Boolean) As String
            If Value Then
                Return "True"
            Else
                Return "False"
            End If
        End Function

        Public Shared Function FromChar(ByVal Value As Char) As String
            Return Value.ToString
        End Function

        Public Shared Function FromInteger(ByVal Value As Integer) As String
            Return Value.ToString()
        End Function

        Public Shared Function FromDecimal(ByVal Value As Decimal) As String
            Return Value.ToString()
        End Function

        Public Shared Function FromDecimal(ByVal Value As Decimal, ByVal NumberFormat As System.Globalization.NumberFormatInfo) As String
            Return Value.ToString(NumberFormat)
        End Function

        Public Shared Function FromObject(ByVal Value As Object) As String
            If Value Is Nothing Then
                Return Nothing
            End If

            Dim type1 As Type = Value.GetType()
            Select Case Type.GetTypeCode(type1)
                Case TypeCode.Boolean
                    Return Convert.ToString(DirectCast(Value, Boolean))
                Case TypeCode.Byte
                    Return Convert.ToString(DirectCast(Value, Byte))
                Case TypeCode.Char
                    Return Convert.ToString(DirectCast(Value, Char))
                Case TypeCode.DateTime
                    ' Return StringType.FromDate(DirectCast(Value, Date))
                    Return StringType.FromDate(DateType.FromObject(Value))
                Case TypeCode.Double
                    Return Convert.ToString(DirectCast(Value, Double))
                Case TypeCode.Decimal
                    Return Convert.ToString(DirectCast(Value, Decimal))
                Case TypeCode.Int32
                    Return Convert.ToString(DirectCast(Value, Integer))
                Case TypeCode.Int16
                    Return Convert.ToString(DirectCast(Value, Short))
                Case TypeCode.Int64
                    Return Convert.ToString(DirectCast(Value, Long))
                Case TypeCode.Single
                    Return Convert.ToString(DirectCast(Value, Single))
                Case TypeCode.String
                    ' do nothing.
                    Return Value.ToString()
                Case TypeCode.SByte
                    Return Convert.ToString(DirectCast(Value, SByte))
                Case TypeCode.UInt32
                    Return Convert.ToString(DirectCast(Value, UInteger))
                Case TypeCode.UInt16
                    Return Convert.ToString(DirectCast(Value, UShort))
                Case TypeCode.UInt64
                    Return Convert.ToString(DirectCast(Value, ULong))
                Case Else 'TypeCode.Object and other
                    If TypeOf Value Is Char() Then Return New String(DirectCast(Value, Char()))
                    Throw New InvalidCastException("Conversion from type '" + Utils.VBFriendlyName(type1) + "' to type 'String' is not valid.")
            End Select
        End Function

        Public Shared Function FromDouble(ByVal value As Double) As String
            Return value.ToString()
        End Function

        Public Shared Function FromDouble(ByVal Value As Double, ByVal NumberFormat As System.Globalization.NumberFormatInfo) As String
            Return Value.ToString(NumberFormat)
        End Function

        Public Shared Function FromByte(ByVal value As Byte) As String
            Return value.ToString()
        End Function

        Public Shared Function FromSingle(ByVal value As Single) As String
            Return value.ToString()
        End Function

        Public Shared Function FromSingle(ByVal Value As Single, ByVal NumberFormat As System.Globalization.NumberFormatInfo) As String
            Return Value.ToString(NumberFormat)
        End Function

        Public Shared Function FromLong(ByVal value As Long) As String
            Return value.ToString()
        End Function

        Public Shared Function FromShort(ByVal value As Short) As String
            Return value.ToString()
        End Function

        Public Shared Function StrCmp(ByVal sLeft As String, ByVal sRight As String, ByVal textCompare As Boolean) As Integer
#If TRACE Then
            System.Console.WriteLine("TRACE:StringType.StrCmp: {0} {1}", sLeft, sRight)
#End If

            If sLeft Is Nothing Then
                sLeft = ""
            End If

            If sRight Is Nothing Then
                sRight = ""
            End If

            If textCompare Then
                Return sLeft.CompareTo(sRight)
            Else
                Return String.CompareOrdinal(sLeft, sRight)
            End If
        End Function

        Private Const OleAutomationEpochYear As Integer = 1899
        Private Const OleAutomationEpochMonth As Integer = 12
        Private Const OleAutomationEpochDay As Integer = 30

        Public Shared Function FromDate(ByVal value As DateTime) As String
            Dim timeTicks As Long = value.TimeOfDay.Ticks
            If timeTicks = value.Ticks OrElse (value.Year = OleAutomationEpochYear AndAlso value.Month = OleAutomationEpochMonth AndAlso value.Day = OleAutomationEpochDay) Then
                Return value.ToString("T")
            End If
            If timeTicks = 0 Then
                Return value.ToString("d")
            End If
            Return value.ToString("G")
        End Function
        Public Shared Sub MidStmtStr(ByRef sDest As String, ByVal StartPosition As Integer, ByVal MaxInsertLength As Integer, ByVal sInsert As String)
            Dim destLen As Integer = sDest.Length
            Dim LenToInsert As Integer

            If MaxInsertLength > sInsert.Length Then
                LenToInsert = sInsert.Length
            ElseIf MaxInsertLength > (destLen - StartPosition) Then
                LenToInsert = ((destLen - StartPosition) + 1)
            Else
                LenToInsert = MaxInsertLength
            End If

            sDest = sDest.Remove(StartPosition - 1, LenToInsert)
            sDest = sDest.Insert(StartPosition - 1, sInsert.Substring(0, LenToInsert))

        End Sub
        Public Shared Function StrLike(ByVal Source As String, ByVal Pattern As String, ByVal CompareOption As Microsoft.VisualBasic.CompareMethod) As Boolean
            Dim text As String = If(Source, "")
            Dim tokens As List(Of LikeToken) = ParseLikePattern(If(Pattern, ""))
            Dim textMode As Boolean = (CompareOption = CompareMethod.Text)
            Return MatchLike(text, 0, tokens, 0, textMode)
        End Function

        Private Enum LikeKind
            Literal
            AnyChar
            AnyDigit
            AnyString
            CharList
        End Enum

        Private Class LikeRange
            Public Low As Char
            Public High As Char
        End Class

        Private Class LikeToken
            Public Kind As LikeKind
            Public Ch As Char
            Public Negate As Boolean
            Public Ranges As New List(Of LikeRange)
        End Class

        Private Shared Function InvalidPattern() As ArgumentException
            Return New ArgumentException("Argument 'Pattern' is not a valid value.")
        End Function

        Private Shared Function ParseLikePattern(ByVal pattern As String) As List(Of LikeToken)
            Dim tokens As New List(Of LikeToken)
            Dim pos As Integer = 0
            While pos < pattern.Length
                Dim c As Char = pattern(pos)
                Dim token As New LikeToken
                Select Case c
                    Case "?"c
                        token.Kind = LikeKind.AnyChar
                    Case "#"c
                        token.Kind = LikeKind.AnyDigit
                    Case "*"c
                        token.Kind = LikeKind.AnyString
                        If tokens.Count > 0 AndAlso tokens(tokens.Count - 1).Kind = LikeKind.AnyString Then
                            pos += 1
                            Continue While
                        End If
                    Case "["c
                        Dim close As Integer = pattern.IndexOf("]"c, pos + 1)
                        If close < 0 Then Throw InvalidPattern()
                        Dim list As String = pattern.Substring(pos + 1, close - pos - 1)
                        pos = close
                        If list.Length = 0 Then
                            pos += 1
                            Continue While
                        End If
                        token.Kind = LikeKind.CharList
                        If list(0) = "!"c AndAlso list.Length > 1 Then
                            token.Negate = True
                            list = list.Substring(1)
                        End If
                        Dim i As Integer = 0
                        While i < list.Length
                            Dim range As New LikeRange
                            range.Low = list(i)
                            range.High = list(i)
                            If i + 2 < list.Length AndAlso list(i + 1) = "-"c Then
                                range.High = list(i + 2)
                                If range.High < range.Low Then Throw InvalidPattern()
                                i += 2
                            End If
                            token.Ranges.Add(range)
                            i += 1
                        End While
                    Case Else
                        token.Kind = LikeKind.Literal
                        token.Ch = c
                End Select
                tokens.Add(token)
                pos += 1
            End While
            Return tokens
        End Function

        Private Shared Function LikeCompare(ByVal a As Char, ByVal b As Char, ByVal textMode As Boolean) As Integer
            If Not textMode Then Return a.CompareTo(b)
            Return System.Globalization.CultureInfo.CurrentCulture.CompareInfo.Compare(a.ToString(), b.ToString(), Strings.TextCompareOptions)
        End Function

        Private Shared Function MatchesToken(ByVal token As LikeToken, ByVal c As Char, ByVal textMode As Boolean) As Boolean
            Select Case token.Kind
                Case LikeKind.AnyChar
                    Return True
                Case LikeKind.AnyDigit
                    Return Char.IsDigit(c)
                Case LikeKind.Literal
                    Return LikeCompare(c, token.Ch, textMode) = 0
                Case Else
                    Dim found As Boolean = False
                    For Each range As LikeRange In token.Ranges
                        If range.Low = range.High Then
                            found = (LikeCompare(c, range.Low, textMode) = 0)
                        Else
                            found = (LikeCompare(c, range.Low, textMode) >= 0 AndAlso LikeCompare(c, range.High, textMode) <= 0)
                        End If
                        If found Then Exit For
                    Next
                    Return found <> token.Negate
            End Select
        End Function

        Private Shared Function MatchLike(ByVal text As String, ByVal textPos As Integer, ByVal tokens As List(Of LikeToken), ByVal tokenPos As Integer, ByVal textMode As Boolean) As Boolean
            While tokenPos < tokens.Count
                Dim token As LikeToken = tokens(tokenPos)
                If token.Kind = LikeKind.AnyString Then
                    For start As Integer = textPos To text.Length
                        If MatchLike(text, start, tokens, tokenPos + 1, textMode) Then Return True
                    Next
                    Return False
                End If
                If textPos >= text.Length OrElse Not MatchesToken(token, text(textPos), textMode) Then Return False
                textPos += 1
                tokenPos += 1
            End While
            Return textPos = text.Length
        End Function

        Public Shared Function StrLikeBinary(ByVal Source As String, ByVal Pattern As String) As Boolean
            Return StrLike(Source, Pattern, CompareMethod.Binary)
        End Function
        Public Shared Function StrLikeText(ByVal Source As String, ByVal Pattern As String) As Boolean
            Return StrLike(Source, Pattern, CompareMethod.Text)
        End Function
    End Class
End Namespace
