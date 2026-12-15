'
' Conversion.vb
'
' Author:
'   Mizrahi Rafael (rafim@mainsoft.com)
'   Guy Cohen (guyc@mainsoft.com)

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
Imports System
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports Microsoft.VisualBasic.CompilerServices
Imports System.Globalization

Namespace Microsoft.VisualBasic
    <StandardModule()> _
    Public NotInheritable Class Conversion
        Public Shared Function ErrorToString() As String
            Return Information.Err.Description
        End Function
        Public Shared Function ErrorToString(ByVal ErrorNumber As Integer) As String
            Dim rm As New Resources.ResourceManager("strings", [Assembly].GetExecutingAssembly())

            Dim strDescription As String

#If TRACE Then
            Console.WriteLine("TRACE:Conversion.ErrorToString:input:" + ErrorNumber.ToString())
#End If

            'FIXMSDN: If (ErrorNumber < 0) Or (ErrorNumber >= 65535) Then
            If (ErrorNumber >= 65535) Then
                Throw New ArgumentException("Error number must be within the range 0 to 65535.")
            End If

            If (ErrorNumber = 0) Then
                Return ""
            End If

            strDescription = rm.GetString("ERR" + ErrorNumber.ToString())

            'Application-defined or object-defined error.
            If strDescription Is Nothing Then
                strDescription = rm.GetString("ERR95")
            End If

            Return strDescription
        End Function
        Public Shared Function Fix(ByVal Number As Decimal) As Decimal
            Return Math.Sign(Number) * Conversion.Int(System.Math.Abs(Number))
        End Function
        Public Shared Function Fix(ByVal Number As Double) As Double
            Return Math.Sign(Number) * Conversion.Int(System.Math.Abs(Number))
        End Function
        Public Shared Function Fix(ByVal Number As Integer) As Integer
            Return Number
        End Function
        Public Shared Function Fix(ByVal Number As Long) As Long
            Return Number
        End Function
        Public Shared Function Fix(ByVal Number As Object) As Object
            Return RoundToInteger(Number, True)
        End Function
        Public Shared Function Fix(ByVal Number As Short) As Short
            Return Number
        End Function
        Public Shared Function Fix(ByVal Number As Single) As Single
            Return Math.Sign(Number) * Conversion.Int(System.Math.Abs(Number))
        End Function

        Public Shared Function Hex(ByVal Number As Byte) As String
            Return Convert.ToString(Number, 16).ToUpper
        End Function

        Public Shared Function Hex(ByVal Number As Integer) As String
            Return Convert.ToString(Number, 16).ToUpper
        End Function

        Public Shared Function Hex(ByVal Number As Long) As String
            Return Convert.ToString(Number, 16).ToUpper
        End Function

        Public Shared Function Hex(ByVal Number As Short) As String
            Return Convert.ToString(Number, 16).ToUpper
        End Function

        Public Shared Function Hex(ByVal Number As Object) As String
            Return RadixString(Number, 16)
        End Function

        Private Shared Function RadixString(ByVal Number As Object, ByVal radix As Integer) As String
            If Number Is Nothing Then Throw NullNumber()
            Select Case Type.GetTypeCode(Number.GetType())
                Case TypeCode.Byte : Return Convert.ToString(DirectCast(Number, Byte), radix).ToUpper
                Case TypeCode.SByte : Return Convert.ToString(CByte(DirectCast(Number, SByte) And &HFF), radix).ToUpper
                Case TypeCode.Int16 : Return Convert.ToString(DirectCast(Number, Short), radix).ToUpper
                Case TypeCode.UInt16 : Return Convert.ToString(DirectCast(Number, UShort), radix).ToUpper
                Case TypeCode.Int32 : Return Convert.ToString(DirectCast(Number, Integer), radix).ToUpper
                Case TypeCode.UInt32 : Return Convert.ToString(DirectCast(Number, UInteger), radix).ToUpper
                Case TypeCode.UInt64 : Return Convert.ToString(LongUnchecked(DirectCast(Number, ULong)), radix).ToUpper
                Case TypeCode.Int64 : Return SizedRadixString(DirectCast(Number, Long), radix)
                Case TypeCode.Single, TypeCode.Double, TypeCode.Decimal
                    Return SizedRadixString(CLng(NumericConv.IntegralFromObject(Number, "Long", Long.MinValue, Long.MaxValue)), radix)
                Case TypeCode.String
                    Return SizedRadixString(LongType.FromString(DirectCast(Number, String)), radix)
            End Select
            Throw New ArgumentException(Utils.GetResourceString("Argument_InvalidValueType2", "Number", Utils.VBFriendlyName(Number.GetType())))
        End Function

        Private Shared Function SizedRadixString(ByVal value As Long, ByVal radix As Integer) As String
            If value >= Integer.MinValue AndAlso value <= Integer.MaxValue Then Return Convert.ToString(CInt(value), radix).ToUpper
            If radix = 8 Then Return LongOctal(value)
            Return Convert.ToString(value, radix).ToUpper
        End Function

        Private Const FullLengthLongOctal As Integer = 22

        Private Shared Function LongOctal(ByVal value As Long) As String
            Dim text As String = Convert.ToString(value, 8)
            If text.Length < FullLengthLongOctal Then Return text
            Dim rest As String = text.Substring(1).TrimStart("0"c)
            Return "1" + If(rest.Length = 0, "0", rest)
        End Function

        Public Shared Function Int(ByVal Number As Decimal) As Decimal
            Return Decimal.Floor(Number)
        End Function
        Public Shared Function Int(ByVal Number As Double) As Double
            Return Math.Floor(Number)
        End Function
        Public Shared Function Int(ByVal Number As Integer) As Integer
            Return Number
        End Function
        Public Shared Function Int(ByVal Number As Long) As Long
            Return Number
        End Function
        Public Shared Function Int(ByVal Number As Object) As Object
            Return RoundToInteger(Number, False)
        End Function

        Private Shared Function NullNumber() As ArgumentNullException
            Return New ArgumentNullException(Utils.GetResourceString("Argument_InvalidNullValue1", "Number"))
        End Function

        Private Shared Function RoundToInteger(ByVal Number As Object, ByVal truncate As Boolean) As Object
            If Number Is Nothing Then Throw NullNumber()
            Select Case Type.GetTypeCode(Number.GetType())
                Case TypeCode.Boolean
                    Return If(DirectCast(Number, Boolean), 1, 0)
                Case TypeCode.Byte, TypeCode.SByte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32, TypeCode.Int64, TypeCode.UInt64
                    Return Number
                Case TypeCode.Decimal
                    Return If(truncate, Conversion.Fix(DirectCast(Number, Decimal)), Conversion.Int(DirectCast(Number, Decimal)))
                Case TypeCode.Single
                    Return If(truncate, Conversion.Fix(DirectCast(Number, Single)), Conversion.Int(DirectCast(Number, Single)))
                Case TypeCode.Double
                    Return If(truncate, Conversion.Fix(DirectCast(Number, Double)), Conversion.Int(DirectCast(Number, Double)))
                Case TypeCode.String
                    Dim d As Double = DoubleType.FromString(DirectCast(Number, String))
                    Return If(truncate, Conversion.Fix(d), Conversion.Int(d))
                Case TypeCode.Char
                    Return Convert.ToInt16(Number)
            End Select
            Throw New System.ArgumentException("Type of argument 'Number' is '" + Number.GetType.FullName + "', which is not numeric.")
        End Function
        Public Shared Function Int(ByVal Number As Short) As Short
            Return Number
        End Function
        Public Shared Function Int(ByVal Number As Single) As Single
            Return System.Convert.ToSingle(Math.Floor(Number))
        End Function
        Public Shared Function Oct(ByVal Number As Byte) As String
            Return Convert.ToString(Number, 8).ToUpper
        End Function
        Public Shared Function Oct(ByVal Number As Integer) As String
            Return Convert.ToString(Number, 8).ToUpper
        End Function
        Public Shared Function Oct(ByVal Number As Long) As String
            Return LongOctal(Number)
        End Function
        Public Shared Function Oct(ByVal Number As Object) As String
            Return RadixString(Number, 8)
        End Function

        Public Shared Function Oct(ByVal Number As Short) As String
            Return Convert.ToString(Number, 8).ToUpper
        End Function

        Public Shared Function Str(ByVal Number As Object) As String
            If Number Is Nothing Then Throw NullNumber()
            Dim invariant As CultureInfo = CultureInfo.InvariantCulture
            Select Case Type.GetTypeCode(Number.GetType())
                Case TypeCode.Boolean
                    Return If(DirectCast(Number, Boolean), "True", "False")
                Case TypeCode.DBNull
                    Return "Null"
                Case TypeCode.Byte, TypeCode.SByte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32, TypeCode.Int64, TypeCode.UInt64, TypeCode.Decimal, TypeCode.Single, TypeCode.Double
                    Return SignedText(Number, invariant)
                Case TypeCode.String
                    Dim value As Double
                    Try
                        value = NumericConv.ParseDouble(DirectCast(Number, String), Nothing)
                    Catch exception As System.FormatException
                        Throw New System.InvalidCastException("Argument 'Number' cannot be converted to a numeric value.")
                    End Try
                    Return SignedText(value, invariant)
            End Select
            Throw New System.InvalidCastException("Argument 'Number' cannot be converted to a numeric value.")
        End Function

        Private Shared Function SignedText(ByVal Number As Object, ByVal culture As CultureInfo) As String
            Dim text As String = Convert.ToString(Convert.ChangeType(Number, Type.GetTypeCode(Number.GetType()), culture), culture)
            If text.StartsWith("-", StringComparison.Ordinal) Then Return text
            Return " " + text
        End Function
        Public Shared Function Val(ByVal Expression As Char) As Integer
            'only '0' - '9' are acceptable
            If Strings.Asc(Expression) >= Strings.Asc("0"c) And Strings.Asc(Expression) <= Strings.Asc("9"c) Then
                Return Strings.Asc(Expression) - Strings.Asc("0"c)
            Else
                'everything else is 0
                Return 0
            End If
        End Function
        Public Shared Function Val(ByVal Expression As Object) As Double
            If Expression Is Nothing Then
                Return Val("")
            End If

            Select Case Type.GetTypeCode(Expression.GetType())
                Case TypeCode.Char
                    Return Val(DirectCast(Expression, Char))
                Case TypeCode.String
                    Return Val(DirectCast(Expression, String))
                Case TypeCode.Boolean
                    Return If(DirectCast(Expression, Boolean), -1.0R, 0.0R)
                Case TypeCode.Byte, TypeCode.SByte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32, TypeCode.Int64, TypeCode.UInt64, TypeCode.Decimal
                    Return Convert.ToDouble(Convert.ToDecimal(Expression, CultureInfo.InvariantCulture))
                Case TypeCode.Single, TypeCode.Double
                    Return Convert.ToDouble(Expression)
                Case TypeCode.DateTime
                    Return Val(StringType.FromDate(DirectCast(Expression, Date)))
            End Select
            If TypeOf Expression Is Char() Then Return Val(New String(DirectCast(Expression, Char())))
            Throw New System.ArgumentException(Utils.GetResourceString("Argument_InvalidValueType2", "Expression", Utils.VBFriendlyName(Expression.GetType())))
        End Function

        Public Shared Function Val(ByVal InputStr As String) As Double
            Dim l as Integer

            If InputStr Is Nothing Then
                Return 0.0
            End If

#If TRACE Then
            Console.WriteLine("TRACE:Conversion.Val:input:" + InputStr)
#End If

            l = InputStr.Length
            if l = 0 Then
                Return 0.0
            End If

            Dim c As Char
            Dim cis As UShort
            Dim pos as Integer
            Dim mantissa As Double
            Dim mantissa_coef As Double
            Dim mantissa_sign As Integer
            Dim exponent As Double
            Dim exponent_sign As Integer
            Dim in_fraction As Boolean
            Dim in_exponent As Boolean
            Dim expect_sign As Boolean

            pos = 0
            c = InputStr.Chars(pos)
            While pos < l And (c = " "c Or c = ControlChars.Tab Or c = ControlChars.Cr Or c = ControlChars.Lf)
                pos = pos + 1
                if pos = l Then
                    Return 0.0
                End If
                c = InputStr.Chars(pos)
            End While

            If c = "&"c Then
                Dim is_hex As Boolean
                Dim value as Int64
                Dim p as Integer
                Dim len as Integer

                If (l - pos ) < 3 Then
                    Return 0.0
                End If

                c = InputStr.Chars(pos + 1)
                if c = "h"c Or c = "H"c Then
                    is_hex = True
                ElseIf c <> "o"c And c <> "O"c Then
                    Return 0.0
                End If

                value = 0
                pos = pos + 2
                If is_hex Then
                    Dim digit as UInt16

                    len = 0

                    For p = 0 To l - pos - 1
                        c = InputStr.Chars(pos + p)
                        If c = " "c Or c = ControlChars.Tab Or c = ControlChars.Cr Or c = ControlChars.Lf Then
                            Continue For
                        End If

                        cis = Convert.ToUInt16(c)

                        If cis >= 48 And cis <= 57 Then
                            digit = cis - 48us
                        ElseIf cis >= 97 And cis <= 102
                            digit = cis - 97us + 10us
                        ElseIf cis >= 65 And cis <= 70
                            digit = cis - 65us + 10us
                        Else
                            Exit For
                        End If

                        len = len + 1

                        If len = 16 Then
                            If (value And (1l << 59)) <> 0 Then
                                value = ((Not value) << 4) Or (15 - digit)
                                if value = Int64.MaxValue Then
                                    value = Int64.MinValue
                                Else
                                    value = -(value + 1)
                                End If
                            Else
                                value = value * 16i + digit
                            End If
                            Exit For
                        End IF
                        value = value * 16i + digit
                    Next

                    If (len = 4) And ((value And (1ui << 15)) <> 0) Then
                        Return Convert.ToDouble(value) - Math.Pow(2.0, 16)
                    ElseIf len = 8 And ((value And (1ui << 31)) <> 0) Then
                        Return Convert.ToDouble(value) - Math.Pow(2.0, 32)
                    'ElseIf (uvalue And (1ui << 63)) <> 0
                    End If
                Else
                    For p = 0 To l - 1 - pos
                        c = InputStr.Chars(pos + p)
                        If c = " "c Or c = ControlChars.Tab Or c = ControlChars.Cr Or c = ControlChars.Lf Then
                            Continue For
                        End If

                        cis = Convert.ToUInt16(c)

                        If cis >= 48 And cis <= 55 Then
                            value = value * 8 + cis - 48us
                        Else
                            Exit For
                        End If
                    Next
                End If
                Return Convert.ToDouble(value)
            End If

            mantissa = 0.0
            mantissa_sign = 0
            mantissa_coef = 1.0
            exponent = 0.0
            exponent_sign = 0
            in_fraction = False
            in_exponent = False
            expect_sign = True
            While True
                cis = Convert.ToUInt16(c)
                If cis >= 48 And cis <= 57 Then
                    expect_sign = False
                    If in_exponent Then
                        exponent = exponent * 10.0 + (cis - 48)
                    Else
                        If in_fraction
                            mantissa_coef = mantissa_coef * 10.0
                        End If
                        mantissa = mantissa * 10.0 + (cis - 48)
                    End If
                Else
                    Select Case cis
                        Case 32, 9, 10, 13
                            Exit Select

                        Case 46 '"."
                            If in_fraction or in_exponent Then
                                Exit While
                            End If
                            expect_sign = False
                            in_fraction = True

                        Case 101, 69, 100, 68 '"e", "E", "d", "D"
                            If in_exponent Then
                                Exit While
                            End If
                            in_exponent = True
                            exponent_sign = 1
                            expect_sign = True

                        Case 43 '+'
                            If not expect_sign Then
                                Exit While
                            End If
                            If in_exponent Then
                                exponent_sign = 1
                            Else
                                mantissa_sign = 1
                            End If
                            expect_sign = False

                        Case 45 '-'
                            If not expect_sign Then
                                Exit While
                            End If
                            If in_exponent Then
                                exponent_sign = -1
                            Else
                                mantissa_sign = -1
                            End If
                            expect_sign = False

                        Case Else
                            Exit While
                    End Select
                End If
                pos = pos + 1
                If pos = l Then
                    Exit While
                End If
                c = InputStr.Chars(pos)
            End While

            If in_exponent Then
                mantissa = mantissa * Math.Pow(10.0, exponent_sign * exponent)
                If Double.IsInfinity(mantissa) Then
                    Throw New OverflowException(Utils.GetResourceString("ERR6"))
                End If
            End If

            If in_fraction Then
                mantissa = mantissa / mantissa_coef
            End If

            If mantissa_sign = -1 Then
                mantissa = -mantissa
            End If
            Return mantissa
        End Function

        <CLSCompliant(False)> _
        Public Shared Function Hex(ByVal Number As SByte) As String
            Return Convert.ToString(CByte(Number And &HFF), 16).ToUpper
        End Function
        <CLSCompliant(False)> _
        Public Shared Function Hex(ByVal Number As UShort) As String
            Return Convert.ToString(Number, 16).ToUpper
        End Function
        <CLSCompliant(False)> _
        Public Shared Function Hex(ByVal Number As UInteger) As String
            Return Convert.ToString(Number, 16).ToUpper
        End Function

        <StructLayout(LayoutKind.Explicit)>
        Private Structure LongUnion
            <FieldOffset(0)> Public Lng as Long
            <FieldOffset(0)> Public ULng as ULong
        End Structure

        Private Shared Function LongUnchecked(ByVal Number as ULong) As Long
            Dim LU As New LongUnion
            LU.ULng = Number
            Return LU.Lng
        End Function

        <CLSCompliant(False)> _
        Public Shared Function Hex(ByVal Number As ULong) As String
            Return Convert.ToString(LongUnchecked(Number), 16).ToUpper
        End Function
        <CLSCompliant(False)> _
        Public Shared Function Oct(ByVal Number As SByte) As String
            Return Convert.ToString(CByte(Number And &HFF), 8).ToUpper
        End Function
        <CLSCompliant(False)> _
        Public Shared Function Oct(ByVal Number As UShort) As String
            Return Convert.ToString(Number, 8).ToUpper
        End Function
        <CLSCompliant(False)> _
        Public Shared Function Oct(ByVal Number As UInteger) As String
            Return Convert.ToString(Number, 8).ToUpper
        End Function
        <CLSCompliant(False)> _
        Public Shared Function Oct(ByVal Number As ULong) As String
            Return Convert.ToString(LongUnchecked(Number), 8).ToUpper
        End Function
    End Class
End Namespace
