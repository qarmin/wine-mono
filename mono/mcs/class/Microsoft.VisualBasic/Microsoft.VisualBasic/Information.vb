'
' Information.vb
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
Imports Microsoft.VisualBasic.CompilerServices
Imports System.ComponentModel

Namespace Microsoft.VisualBasic
    <StandardModule()> _
    Public NotInheritable Class Information
        <EditorBrowsable(EditorBrowsableState.Never)> _
        Public Shared Function Erl() As Integer
            Return Err.Erl
        End Function
        Public Shared Function Err() As Microsoft.VisualBasic.ErrObject
            ' VB Err keyword is compiled into ErrObject which is stored at ProjectData.
            ' ProjectData is a singelton for all VB library.
            Dim pd As CompilerServices.ProjectData
            pd = CompilerServices.ProjectData.Instance

            Return pd.ProjectError
        End Function
        Public Shared Function IsArray(ByVal VarName As Object) As Boolean
            If VarName Is Nothing Then
                Return False
            End If
            If TypeOf VarName Is Array Then
                Return True
            Else
                Return False
            End If
        End Function
        Public Shared Function IsDate(ByVal Expression As Object) As Boolean
            If Expression Is Nothing Then Return False
            If TypeOf Expression Is Date Then Return True
            If TypeOf Expression Is String Then
                Try
                    Convert.ToDateTime(Expression)
                    Return True
                Catch ex As Exception
                    Return False
                End Try

            End If
            Return False
        End Function
        Public Shared Function IsDBNull(ByVal Expression As Object) As Boolean
            If Expression Is Nothing Then
                Return False
            End If
            If TypeOf Expression Is DBNull Then
                Return True
            Else
                Return False
            End If

        End Function
        Public Shared Function IsError(ByVal Expression As Object) As Boolean
            If TypeOf Expression Is System.Exception Then
                Return True
            Else
                Return False
            End If
        End Function
        Public Shared Function IsNothing(ByVal Expression As Object) As Boolean
            If Expression Is Nothing Then
                Return True
            Else
                Return False
            End If
        End Function
        Private Const NumericStyles As Globalization.NumberStyles = Globalization.NumberStyles.Float Or Globalization.NumberStyles.AllowThousands Or Globalization.NumberStyles.AllowParentheses Or Globalization.NumberStyles.AllowTrailingSign

        Private Shared Function IsNumericText(ByVal text As String) As Boolean
            Dim bits As ULong
            Try
                If NumericConv.TryHexOctal(text, bits) Then Return True
            Catch ex As FormatException
                Return False
            Catch ex As OverflowException
                Return False
            End Try
            Return Double.TryParse(text, NumericStyles, Nothing, 0)
        End Function

        Public Shared Function IsNumeric(ByVal Expression As Object) As Boolean
            If Expression Is Nothing Then Return False
            If TypeOf Expression Is Char() Then Throw New NullReferenceException()

            Select Case Type.GetTypeCode(Expression.GetType)
                Case TypeCode.Byte, TypeCode.Int16, TypeCode.Int32, TypeCode.Int64, TypeCode.Double, TypeCode.Single, TypeCode.Decimal, TypeCode.Boolean
                    Return True
                Case TypeCode.UInt16, TypeCode.UInt32, TypeCode.UInt64, TypeCode.SByte
                    Return True
                Case TypeCode.String
                    Return IsNumericText(DirectCast(Expression, String))
                Case TypeCode.Char
                    Return IsNumericText(DirectCast(Expression, Char).ToString())
                Case Else
                    Return False
            End Select
        End Function
        Public Shared Function IsReference(ByVal Expression As Object) As Boolean
            If TypeOf Expression Is ValueType Then
                Return False
            Else
                Return True
            End If
        End Function
        Private Shared Function CheckedRank(ByVal Array As System.Array, ByVal Rank As Integer) As Integer
            If Array Is Nothing Then Throw New ArgumentNullException(Utils.GetResourceString("Argument_InvalidNullValue1", "Array"))
            If Rank < 1 OrElse Rank > Array.Rank Then Throw New RankException(Utils.GetResourceString("Argument_InvalidRank1", "Rank"))
            Return Rank - 1
        End Function

        Public Shared Function LBound(ByVal Array As System.Array, Optional ByVal Rank As Integer = 1) As Integer
            ' VB rank start at 1, but System.Array.Rank starts at 0
            Return Array.GetLowerBound(CheckedRank(Array, Rank))
        End Function
        Public Shared Function QBColor(ByVal Color As Integer) As Integer
            If (Color < 0 Or Color > 15) Then Throw New System.ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Color"))
            Dim tmp_arr() As Integer = {0, 8388608, 32768, 8421376, 128, 8388736, 32896, _
                                        12632256, 8421504, 16711680, 65280, 16776960, 255, _
                                        16711935, 65535, 16777215}
            Return tmp_arr(Color)

        End Function
        Private Const MaxColorComponent As Integer = 255
        Private Const GreenShift As Integer = 8
        Private Const BlueShift As Integer = 16

        Public Shared Function RGB(ByVal Red As Integer, ByVal Green As Integer, ByVal Blue As Integer) As Integer
            If (Red < 0) Then Throw New System.ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Red"))
            If (Green < 0) Then Throw New System.ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Green"))
            If (Blue < 0) Then Throw New System.ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Blue"))

            Return Math.Min(Red, MaxColorComponent) Or (Math.Min(Green, MaxColorComponent) << GreenShift) Or (Math.Min(Blue, MaxColorComponent) << BlueShift)
        End Function
        Public Shared Function SystemTypeName(ByVal VbName As String) As String
            Dim lower As String = VbName.ToLower()

            If String.Equals(lower, "boolean") Then
                Return "System.Boolean"
            ElseIf String.Equals(lower, "byte") Then
                Return "System.Byte"
            ElseIf String.Equals(lower, "char") Then
                Return "System.Char"
            ElseIf String.Equals(lower, "date") Then
                Return "System.DateTime"
            ElseIf String.Equals(lower, "decimal") Then
                Return "System.Decimal"
            ElseIf String.Equals(lower, "double") Then
                Return "System.Double"
            ElseIf String.Equals(lower, "integer") Then
                Return "System.Int32"
            ElseIf String.Equals(lower, "long") Then
                Return "System.Int64"
            ElseIf String.Equals(lower, "object") Then
                Return "System.Object"
            ElseIf String.Equals(lower, "short") Then
                Return "System.Int16"
            ElseIf String.Equals(lower, "single") Then
                Return "System.Single"
            ElseIf String.Equals(lower, "string") Then
                Return "System.String"
            Else
                Return Nothing
            End If
        End Function

        Friend Shared Function VBName(ByVal tp As Type) As String
            Select Case Type.GetTypeCode(tp)
                Case TypeCode.Boolean
                    Return "Boolean"
                Case TypeCode.Byte
                    Return "Byte"
                Case TypeCode.Char
                    Return "Char"
                Case TypeCode.DateTime
                    Return "Date"
                Case TypeCode.Decimal
                    Return "Decimal"
                Case TypeCode.Double
                    Return "Double"
                Case TypeCode.Int16
                    Return "Short"
                Case TypeCode.Int32
                    Return "Integer"
                Case TypeCode.Int64
                    Return "Long"
                Case TypeCode.Object
                    If tp Is GetType(Object) Then
                        Return "Object"
                    Else
                        Return tp.Name
                    End If
                Case TypeCode.SByte
                    Return "SByte"
                Case TypeCode.Single
                    Return "Single"
                Case TypeCode.String
                    Return "String"
                Case TypeCode.UInt16
                    Return "UShort"
                Case TypeCode.UInt32
                    Return "UInteger"
                Case TypeCode.UInt64
                    Return "ULong"
                Case Else
                    Return tp.Name
            End Select
        End Function

        Private Shared Function RuntimeTypeName(ByVal varType As Type) As String
            If varType.IsArray Then
                Return RuntimeTypeName(varType.GetElementType()) + "(" + New String(","c, varType.GetArrayRank() - 1) + ")"
            End If
            Select Case Type.GetTypeCode(varType)
                Case TypeCode.SByte, TypeCode.UInt16, TypeCode.UInt32, TypeCode.UInt64
                    Return varType.Name
            End Select
            If varType.IsEnum Then Return varType.Name
            Return Utils.VBFriendlyName(varType)
        End Function

        Public Shared Function TypeName(ByVal VarName As Object) As String
            If VarName Is Nothing Then Return "Nothing"
            If System.Runtime.InteropServices.Marshal.IsComObject(VarName) Then
                Dim interfaceName As String = Microsoft.VisualBasic.CompilerServices.Versioned.ComInterfaceName(VarName)
                If interfaceName IsNot Nothing Then Return interfaceName
            End If
            Return RuntimeTypeName(VarName.GetType())
        End Function
        Public Shared Function UBound(ByVal Array As System.Array, Optional ByVal Rank As Integer = 1) As Integer

            ' VB rank start at 1, but System.Array.Rank starts at 0
            Return Array.GetUpperBound(CheckedRank(Array, Rank))
        End Function
        Public Shared Function VarType(ByVal VarName As Object) As Microsoft.VisualBasic.VariantType

            Dim tmpVar As VariantType = VariantType.Empty
            Dim TmpObjType, TmpStr, TmpObjType2 As String

            If VarName Is Nothing Then Return VariantType.Object
            If TypeOf VarName Is System.Exception Then Return VariantType.Error

            TmpObjType = VarName.GetType.Name.ToLower

            If VarName.GetType.IsEnum Then
                TmpStr = System.Enum.GetUnderlyingType(VarName.GetType).ToString
                '' remove the "System." from the type we get
                TmpObjType = TmpStr.ToLower.Substring(7)
            End If
            If VarName.GetType.IsArray Then
                Dim lastch As Integer = TmpObjType.LastIndexOf("]") - 1
                Dim firstch As Integer = TmpObjType.IndexOf("[") - 1
                TmpObjType2 = TmpObjType.Remove(firstch + 1, (lastch - firstch + 1))
            Else
                TmpObjType2 = TmpObjType
            End If
            If String.Equals(TmpObjType2, "string") Then
                tmpVar = VariantType.String
            ElseIf String.Equals(TmpObjType2, "dbnull") Then
                tmpVar = VariantType.Null
            ElseIf String.Equals(TmpObjType2, "boolean") Then
                tmpVar = VariantType.Boolean
            ElseIf String.Equals(TmpObjType2, "int16") Then
                tmpVar = VariantType.Short
            ElseIf String.Equals(TmpObjType2, "int32") Then
                tmpVar = VariantType.Integer
            ElseIf String.Equals(TmpObjType2, "int64") Then
                tmpVar = VariantType.Long
            ElseIf String.Equals(TmpObjType2, "decimal") Then
                tmpVar = VariantType.Decimal
            ElseIf String.Equals(TmpObjType2, "char") Then
                tmpVar = VariantType.Char
            ElseIf String.Equals(TmpObjType2, "byte") Then
                tmpVar = VariantType.Byte
            ElseIf String.Equals(TmpObjType2, "double") Then
                tmpVar = VariantType.Double
            ElseIf String.Equals(TmpObjType2, "single") Then
                tmpVar = VariantType.Single
            ElseIf String.Equals(TmpObjType2, "datetime") Then
                tmpVar = VariantType.Date
            Else
                'class(Ref) or struct(Val)
                If VarName.GetType.IsValueType Then
                    tmpVar = VariantType.UserDefinedType
                Else '' probably class
                    tmpVar = VariantType.Object
                End If
            End If


            '' Check If got Array Of Arrays then should return VariantType.Array | VariantType.Object 
            If (VarName.GetType.IsArray) AndAlso VarName.GetType.GetElementType Is GetType(System.Array) Then
                Return (VariantType.Array Or VariantType.Object)
            End If

            If VarName.GetType.IsArray Then
                Return (VariantType.Array Or tmpVar)
            End If

            Return tmpVar

        End Function
        Public Shared Function VbTypeName(ByVal UrtName As String) As String

            Dim tmpStr As String
            Dim RetObjType As String


            tmpStr = UrtName.ToLower
            If UrtName.ToLower.StartsWith("system.") Then tmpStr = UrtName.ToLower.Substring(7)

            If String.Equals(tmpStr, "string") Then
                RetObjType = "String"
            ElseIf String.Equals(tmpStr, "int32") Then
                RetObjType = "Integer"
            ElseIf String.Equals(tmpStr, "int16") Then
                RetObjType = "Short"
            ElseIf String.Equals(tmpStr, "int64") Then
                RetObjType = "Long"
            ElseIf String.Equals(tmpStr, "byte") Then
                RetObjType = "Byte"
            ElseIf String.Equals(tmpStr, "boolean") Then
                RetObjType = "Boolean"
            ElseIf String.Equals(tmpStr, "double") Then
                RetObjType = "Double"
            ElseIf String.Equals(tmpStr, "char") Then
                RetObjType = "Char"
            ElseIf String.Equals(tmpStr, "datetime") Then
                RetObjType = "Date"
            ElseIf String.Equals(tmpStr, "single") Then
                RetObjType = "Single"
            ElseIf String.Equals(tmpStr, "object") Then
                RetObjType = "Object"
            ElseIf String.Equals(tmpStr, "decimal") Then
                RetObjType = "Decimal"
            Else
                RetObjType = Nothing
            End If

            Return RetObjType
        End Function
    End Class
End Namespace
