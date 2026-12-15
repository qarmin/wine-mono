Imports System
Imports System.Globalization

Namespace Microsoft.VisualBasic.CompilerServices
    Friend NotInheritable Class NumericConv
        Private Const ParseStyles As NumberStyles = NumberStyles.Any
        Private Const RadixHex As Integer = 16
        Private Const RadixOctal As Integer = 8
        Private Const MaxDecimalDouble As Double = 7.9E+28

        Private Sub New()
        End Sub

        Friend Shared Function TypeCastError(ByVal value As Object, ByVal target As String) As InvalidCastException
            Return New InvalidCastException(String.Format(Utils.GetResourceString("CastFromTypeToType"), Utils.VBFriendlyName(value.GetType()), target))
        End Function

        Friend Shared Function StringCastError(ByVal value As String, ByVal target As String, ByVal inner As Exception) As InvalidCastException
            Return New InvalidCastException(String.Format(Utils.GetResourceString("CastFromStringToType"), value, target), inner)
        End Function

        Private Shared Function Format(ByVal nf As NumberFormatInfo) As NumberFormatInfo
            If nf Is Nothing Then Return Threading.Thread.CurrentThread.CurrentCulture.NumberFormat
            Return nf
        End Function

        Private Shared Function DigitValue(ByVal c As Char) As Integer
            If c >= "0"c AndAlso c <= "9"c Then Return Convert.ToInt32(c) - Convert.ToInt32("0"c)
            If c >= "a"c AndAlso c <= "f"c Then Return Convert.ToInt32(c) - Convert.ToInt32("a"c) + 10
            If c >= "A"c AndAlso c <= "F"c Then Return Convert.ToInt32(c) - Convert.ToInt32("A"c) + 10
            Return -1
        End Function

        Friend Shared Function TryHexOctal(ByVal value As String, ByRef result As ULong) As Boolean
            Dim s As String = value.Trim()
            If s.Length < 2 OrElse s(0) <> "&"c Then Return False
            Dim radix As Integer
            Select Case Char.ToUpperInvariant(s(1))
                Case "H"c : radix = RadixHex
                Case "O"c : radix = RadixOctal
                Case Else : Return False
            End Select
            If s.Length = 2 Then Throw New FormatException()
            Dim acc As ULong = 0
            For i As Integer = 2 To s.Length - 1
                Dim d As Integer = DigitValue(s(i))
                If d < 0 OrElse d >= radix Then Throw New FormatException()
                If acc > (ULong.MaxValue - CULng(d)) \ CULng(radix) Then Throw New OverflowException()
                acc = acc * CULng(radix) + CULng(d)
            Next
            result = acc
            Return True
        End Function

        Friend Shared Function ParseDecimal(ByVal value As String, ByVal nf As NumberFormatInfo) As Decimal
            Try
                Return Decimal.Parse(value, ParseStyles, Format(nf))
            Catch ex As OverflowException
                Throw New OverflowException()
            End Try
        End Function

        Friend Shared Function ParseDouble(ByVal value As String, ByVal nf As NumberFormatInfo) As Double
            If value Is Nothing Then Return 0
            Dim bits As ULong
            If TryHexOctal(value, bits) Then Return CDbl(BitConverter.ToInt64(BitConverter.GetBytes(bits), 0))
            Return Double.Parse(value, ParseStyles, Format(nf))
        End Function

        Friend Shared Function Round(ByVal value As Double, ByVal min As Decimal, ByVal max As Decimal) As Decimal
            If Double.IsNaN(value) Then Throw New OverflowException()
            Dim r As Double = Math.Round(value, MidpointRounding.ToEven)
            If Math.Abs(r) >= MaxDecimalDouble Then Throw New OverflowException()
            Return CheckRange(CDec(r), min, max)
        End Function

        Friend Shared Function CheckRange(ByVal value As Decimal, ByVal min As Decimal, ByVal max As Decimal) As Decimal
            If value < min OrElse value > max Then Throw New OverflowException()
            Return value
        End Function

        Friend Shared Function IntegralFromString(ByVal value As String, ByVal target As String, ByVal min As Decimal, ByVal max As Decimal, Optional ByVal bclOverflow As Boolean = False) As Decimal
            If value Is Nothing Then Return 0
            Try
                Dim bits As ULong
                If TryHexOctal(value, bits) Then
                    If min < 0 Then Return CheckRange(CDec(BitConverter.ToInt64(BitConverter.GetBytes(bits), 0)), min, max)
                    Return CheckRange(CDec(bits), min, max)
                End If
                Dim rounded As Decimal = Math.Round(ParseDecimal(value, Nothing), MidpointRounding.ToEven)
                If bclOverflow AndAlso (rounded < min OrElse rounded > max) Then Return CDec(Decimal.ToUInt64(rounded))
                Return CheckRange(rounded, min, max)
            Catch ex As FormatException
                Throw StringCastError(value, target, ex)
            End Try
        End Function

        Friend Shared Function IntegralFromObject(ByVal value As Object, ByVal target As String, ByVal min As Decimal, ByVal max As Decimal) As Decimal
            If value Is Nothing Then Return 0
            Select Case Type.GetTypeCode(value.GetType())
                Case TypeCode.Boolean : Return If(DirectCast(value, Boolean), CheckRange(-1D, min, max), 0D)
                Case TypeCode.Byte : Return CheckRange(DirectCast(value, Byte), min, max)
                Case TypeCode.SByte : Return CheckRange(DirectCast(value, SByte), min, max)
                Case TypeCode.Int16 : Return CheckRange(DirectCast(value, Short), min, max)
                Case TypeCode.UInt16 : Return CheckRange(DirectCast(value, UShort), min, max)
                Case TypeCode.Int32 : Return CheckRange(DirectCast(value, Integer), min, max)
                Case TypeCode.UInt32 : Return CheckRange(DirectCast(value, UInteger), min, max)
                Case TypeCode.Int64 : Return CheckRange(DirectCast(value, Long), min, max)
                Case TypeCode.UInt64 : Return CheckRange(DirectCast(value, ULong), min, max)
                Case TypeCode.Single : Return Round(DirectCast(value, Single), min, max)
                Case TypeCode.Double : Return Round(DirectCast(value, Double), min, max)
                Case TypeCode.Decimal : Return CheckRange(Math.Round(DirectCast(value, Decimal), MidpointRounding.ToEven), min, max)
                Case TypeCode.String : Return IntegralFromString(DirectCast(value, String), target, min, max)
            End Select
            Throw TypeCastError(value, target)
        End Function

        Friend Shared Function FloatingFromObject(ByVal value As Object, ByVal target As String, ByVal nf As NumberFormatInfo) As Double
            If value Is Nothing Then Return 0
            Select Case Type.GetTypeCode(value.GetType())
                Case TypeCode.Boolean : Return If(DirectCast(value, Boolean), -1.0R, 0.0R)
                Case TypeCode.Byte : Return DirectCast(value, Byte)
                Case TypeCode.SByte : Return DirectCast(value, SByte)
                Case TypeCode.Int16 : Return DirectCast(value, Short)
                Case TypeCode.UInt16 : Return DirectCast(value, UShort)
                Case TypeCode.Int32 : Return DirectCast(value, Integer)
                Case TypeCode.UInt32 : Return DirectCast(value, UInteger)
                Case TypeCode.Int64 : Return DirectCast(value, Long)
                Case TypeCode.UInt64 : Return DirectCast(value, ULong)
                Case TypeCode.Single : Return DirectCast(value, Single)
                Case TypeCode.Double : Return DirectCast(value, Double)
                Case TypeCode.Decimal : Return CDbl(DirectCast(value, Decimal))
                Case TypeCode.String : Return DoubleFromString(DirectCast(value, String), target, nf)
            End Select
            Throw TypeCastError(value, target)
        End Function

        Friend Shared Function DoubleFromString(ByVal value As String, ByVal target As String, ByVal nf As NumberFormatInfo) As Double
            Try
                Return ParseDouble(value, nf)
            Catch ex As FormatException
                Throw StringCastError(value, target, ex)
            End Try
        End Function

        Friend Shared Function ToSingle(ByVal d As Double) As Single
            If Not Double.IsInfinity(d) AndAlso Not Double.IsNaN(d) AndAlso Math.Abs(d) > Single.MaxValue Then Throw New OverflowException()
            Return CSng(d)
        End Function
    End Class
End Namespace
