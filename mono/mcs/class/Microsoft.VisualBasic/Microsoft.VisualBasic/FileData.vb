'
' FileData.vb
'
' Author:
'   Rolf Bjarne Kvinge (RKvinge@novell.com)
'
' Copyright (C) 2007 Novell, Inc (http://www.novell.com)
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
Imports System.IO
Imports System.Text
Imports Microsoft.VisualBasic.CompilerServices
Imports System.Collections

Namespace Microsoft.VisualBasic
    'http://msdn2.microsoft.com/en-us/library/ms675318.aspx
    Friend Enum FileVariableType
        Empty = 0
        DBNull = 1
        [Short] = 2
        [Integer] = 3
        [Single] = 4
        [Double] = 5
        [Currency] = 6
        [Date] = 7
        [String] = 8
        [Error] = 10
        [Variant] = 12
        [Decimal] = 14
        [Boolean] = 11
        [Byte] = 17
        [Char] = 18 'UnsignedSmallInt in COM docs
        [Long] = 20
        [Structure] = 36

        Array = &H2000

        Binary = 128
        Chapter = 136
        ActualChar = 129
        DBDate = 133
        DBTime = 134
        DBTimeStamp = 135
        FileTime = 64
        Guid = 72
        IDispatch = 9
        IUnknown = 13
        LongVarBinary = 205
        LongVarChar = 201
        LongVarWChar = 203
        Numeric = 131
        PropVariant = 138
        TinyInt = 16
        UnsignedBigInt = 21
        UnsignedInt = 19
        UserDefind = 132
        VarBinary = 204
        VarChar = 200
        VarNumeric = 139
        VarWChar = 202
        WChar = 130

    End Enum

    Friend Class ArrayDescriptor
        Public Rank As Integer
        Public Sizes() As Integer
        Public LowerBounds() As Integer
        Public HasNonZeroLowerBounds As Boolean

        Sub Read(ByVal BinaryStream As BinaryReader)
            Rank = BinaryStream.ReadInt32
            ReDim Sizes(Rank - 1)
            ReDim LowerBounds(Rank - 1)
            For i As Integer = 0 To Rank - 1
                Sizes(i) = BinaryStream.ReadInt32
                LowerBounds(i) = BinaryStream.ReadInt32
                HasNonZeroLowerBounds = HasNonZeroLowerBounds OrElse LowerBounds(i) <> 0
            Next
        End Sub
    End Class

    Friend Class FileData
        Public FileNumber As Integer
        Public FileName As String
        Public Mode As Microsoft.VisualBasic.OpenMode
        Public Access As Microsoft.VisualBasic.OpenAccess
        Public Share As Microsoft.VisualBasic.OpenShare
        Public RecordLength As Integer = -1
        Public RecordWidth As Integer = 0
        Public Stream As FileStream
        Public Writer As StreamWriter
        Public BinaryWriter As BinaryWriter
        Public BinaryReader As BinaryReader
        Private Column As Integer
        Private recordStart As Long = -1
        Private Const LocBlockSize As Integer = 128
        Private Const PrintZoneWidth As Integer = 14
        Private Const TabNextZone As Integer = -1
        Private Const MaxRecordWidth As Integer = 255

        Public Sub New(ByVal FileNumber As Integer, ByVal FileName As String, ByVal Mode As Microsoft.VisualBasic.OpenMode, ByVal Access As Microsoft.VisualBasic.OpenAccess, ByVal Share As Microsoft.VisualBasic.OpenShare, ByVal RecordLength As Integer)
            Me.FileNumber = FileNumber
            Me.FileName = FileName
            Me.Mode = Mode
            Me.Access = Access
            Me.Share = Share

            Me.RecordLength = RecordLength

            If Me.RecordLength = -1 Then
                If Mode = OpenMode.Random Then
                    Me.RecordLength = 128
                End If
            End If

            CreateStream()
            Dim enc As System.Text.Encoding = AnsiEncoding()

            If Me.Access = OpenAccess.Read OrElse Me.Access = OpenAccess.ReadWrite Then
                BinaryReader = New BinaryReader(Stream, enc)
            End If
            If Me.Access = OpenAccess.Write OrElse Me.Access = OpenAccess.ReadWrite Then
                Writer = New StreamWriter(Stream, enc)
                Writer.AutoFlush = True
                BinaryWriter = New BinaryWriter(Stream, enc)
            End If
        End Sub

        Public Sub CreateStream()
            If Access = OpenAccess.Default Then
                Select Case Mode
                    Case OpenMode.Input
                        Access = OpenAccess.Read
                    Case OpenMode.Binary, OpenMode.Random
                        Access = OpenAccess.ReadWrite
                    Case OpenMode.Output, OpenMode.Append
                        Access = OpenAccess.Write
                End Select
            ElseIf Mode = OpenMode.Append AndAlso Access = OpenAccess.ReadWrite Then
                Access = OpenAccess.Write
            End If

            If Share = OpenShare.Default Then Share = OpenShare.LockReadWrite

            Dim ioAccess As System.IO.FileAccess
            Dim ioShare As System.IO.FileShare
            Dim ioMode As System.IO.FileMode

            Select Case Access
                Case OpenAccess.Read
                    ioAccess = FileAccess.Read
                Case OpenAccess.ReadWrite
                    ioAccess = FileAccess.ReadWrite
                Case OpenAccess.Write
                    ioAccess = FileAccess.Write
                Case Else
                    Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR5_Invalid_procedure_call)
            End Select

            Select Case Mode
                Case OpenMode.Append
                    ioMode = FileMode.OpenOrCreate
                Case OpenMode.Binary
                    ioMode = FileMode.OpenOrCreate
                Case OpenMode.Input
                    ioMode = FileMode.Open
                Case OpenMode.Output
                    ioMode = FileMode.OpenOrCreate
                Case OpenMode.Random
                    ioMode = FileMode.OpenOrCreate
                Case Else
                    Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR5_Invalid_procedure_call)
            End Select

            Select Case Share
                Case OpenShare.LockRead
                    ioShare = FileShare.Write
                Case OpenShare.LockReadWrite
                    ioShare = FileShare.None
                Case OpenShare.LockWrite
                    ioShare = FileShare.Read
                Case OpenShare.Shared
                    ioShare = FileShare.ReadWrite
                Case Else
                    Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR5_Invalid_procedure_call)
            End Select

            Stream = New IO.FileStream(FileName, ioMode, ioAccess, ioShare)

            If Mode = OpenMode.Append Then
                Seek(Stream.Length + 1)
            End If
        End Sub

        Public Sub Close()
            If Not Stream Is Nothing Then
                Stream.Close()
                Stream = Nothing
            End If
        End Sub

        Public Sub VerifyFileModes(ByVal ParamArray Modes As OpenMode())
            For i As Integer = 0 To Modes.Length - 1
                If Modes(i) = Mode Then Return
            Next
            Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR54_Bad_file_mode)
        End Sub

        Public Sub VerifyWriteAccess()
            If Access <> OpenAccess.Write AndAlso Access <> OpenAccess.ReadWrite Then
                Select Case Mode
                    Case OpenMode.Output
                        Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR54_Bad_file_mode)
                    Case Else
                        Throw New IOException("File is not opened for write access.")
                End Select
            End If
        End Sub

        Public Sub VerifyReadAccessWeirdly()
            If Access <> OpenAccess.Read AndAlso Access <> OpenAccess.ReadWrite Then
                Throw New NullReferenceException((New NullReferenceException()).Message, New IOException("File is not opened for read access."))
            End If
        End Sub

        Public Sub VerifyReadAccess()
            If Access <> OpenAccess.Read AndAlso Access <> OpenAccess.ReadWrite Then
                Select Case Mode
                    Case OpenMode.Output
                        Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR54_Bad_file_mode)
                    Case Else
                        Throw New IOException("File is not opened for read access.")
                End Select
            End If
        End Sub

        Public Function EOF() As Boolean
            VerifyFileModes(OpenMode.Input, OpenMode.Random, OpenMode.Binary, OpenMode.Output, OpenMode.Append)
            If Mode = OpenMode.Output OrElse Mode = OpenMode.Append Then Return True
            Return Stream.Position >= Stream.Length
        End Function

        Public Sub FileGet(ByRef Value As Boolean, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadInt16 <> 0
        End Sub

        Public Sub FileGet(ByRef Value As Byte, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadByte
        End Sub

        Public Sub FileGet(ByRef Value As Char, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadChar
        End Sub

        Public Sub FileGet(ByRef Value As Date, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = Date.FromOADate(BinaryReader.ReadDouble)
        End Sub

        Public Sub FileGet(ByRef Value As Decimal, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = Decimal.FromOACurrency(BinaryReader.ReadInt64)
        End Sub

        Public Sub FileGet(ByRef Value As Double, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadDouble
        End Sub

        Public Sub FileGet(ByRef Value As Integer, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadInt32
        End Sub

        Public Sub FileGet(ByRef Value As Long, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadInt64
        End Sub

        Public Sub FileGet(ByRef Value As Short, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadInt16
        End Sub

        Public Sub FileGet(ByRef Value As Single, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyReadAccess()

            BeginRecord(RecordNumber)
            Value = BinaryReader.ReadSingle
        End Sub

        Private Sub FileGetBinary(ByRef Value As String, Optional ByVal RecordNumber As Long = -1, Optional ByVal StringIsFixedLength As Boolean = False, Optional ByVal ReadDescriptor As Boolean = False)
            BeginRecord(RecordNumber)
            If IsEOF Then
                Value = Nothing
                Return
            End If

            Dim length As Integer
            If ReadDescriptor Then
                length = BinaryReader.ReadInt16()
            ElseIf Not Value Is Nothing Then
                length = Value.Length
            Else
                Return
            End If

            Try
                Value = New String(BinaryReader.ReadChars(length))
            Catch ex As EndOfStreamException
                Value = String.Empty
            End Try
        End Sub

        Private Sub FileGetRandom(ByRef Value As String, Optional ByVal RecordNumber As Long = -1, Optional ByVal StringIsFixedLength As Boolean = False)
            BeginRecord(RecordNumber)

            If IsEOF Then
                Value = String.Empty
                Return
            End If

            Dim length As Integer
            Dim prefix As Integer = 0
            If StringIsFixedLength = False Then
                length = BinaryReader.ReadInt16()
                prefix = 2
            ElseIf Not Value Is Nothing Then
                length = Value.Length
            Else
                length = 0
            End If

            Try

                If RecordLength < prefix + length Then Throw New IOException("Bad record length.")
                If length = 0 Then
                    Value = Nothing
                Else
                    Value = New String(BinaryReader.ReadChars(length))
                End If
            Catch ex As EndOfStreamException
                Value = String.Empty
            End Try
        End Sub

        Public Sub FileGet(ByRef Value As String, Optional ByVal RecordNumber As Long = -1, Optional ByVal StringIsFixedLength As Boolean = False)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyReadAccess()
            Select Case Mode
                Case OpenMode.Random
                    FileGetRandom(Value, RecordNumber, StringIsFixedLength)
                Case OpenMode.Binary
                    FileGetBinary(Value, RecordNumber, StringIsFixedLength)
                Case Else
                    Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR54_Bad_file_mode)
            End Select
        End Sub

        Public Sub FileGet(ByRef Value As System.Array, Optional ByVal RecordNumber As Long = -1, Optional ByVal ArrayIsDynamic As Boolean = False, Optional ByVal StringIsFixedLength As Boolean = False)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyReadAccess()
            If Value Is Nothing Then Throw New ArgumentException("Cannot determine array type because it is Nothing.")
            BeginRecord(RecordNumber)
            If ArrayIsDynamic Then
                Dim rank As Integer = BinaryReader.ReadInt16()
                Dim lengths() As Integer = New Integer(rank - 1) {}
                Dim lowers() As Integer = New Integer(rank - 1) {}
                For dimension As Integer = 0 To rank - 1
                    lengths(dimension) = BinaryReader.ReadInt32()
                    lowers(dimension) = BinaryReader.ReadInt32()
                Next
                Value = Array.CreateInstance(Value.GetType().GetElementType(), lengths, lowers)
            End If
            ReadElement(Value.GetType(), Value, -1)
        End Sub

        Public Sub FileGet(ByRef Value As System.ValueType, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyReadAccess()
            If Value Is Nothing Then Throw New NullReferenceException
            BeginRecord(RecordNumber)
            Value = DirectCast(ReadStructure(Value), ValueType)
        End Sub

        Private Function FixedStringLength(ByVal field As System.Reflection.FieldInfo) As Integer
            If field Is Nothing Then Return -1
            Dim attrs() As Object = field.GetCustomAttributes(GetType(VBFixedStringAttribute), False)
            If attrs.Length = 0 Then Return -1
            Return DirectCast(attrs(0), VBFixedStringAttribute).Length
        End Function

        Private Sub WriteElement(ByVal Value As Object, ByVal ElementType As Type, ByVal FixedLength As Integer)
            If ElementType.IsArray Then
                For Each item As Object In DirectCast(Value, Array)
                    WriteElement(item, ElementType.GetElementType(), FixedLength)
                Next
            ElseIf ElementType Is GetType(String) Then
                Dim text As String = DirectCast(Value, String)
                If FixedLength >= 0 Then
                    text = If(text, String.Empty).PadRight(FixedLength).Substring(0, FixedLength)
                    Writer.Write(text)
                Else
                    FilePutObjectVariable(text, FileVariableType.String, False, False)
                End If
            ElseIf ElementType.IsPrimitive OrElse ElementType Is GetType(Decimal) OrElse ElementType Is GetType(Date) Then
                FilePutObjectVariable(Value, GetCOMTypeForValue(Value), False)
            Else
                WriteStructure(Value)
            End If
        End Sub

        Private Sub WriteStructure(ByVal Value As Object)
            For Each field As System.Reflection.FieldInfo In Value.GetType().GetFields(System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.Public Or System.Reflection.BindingFlags.NonPublic)
                WriteElement(field.GetValue(Value), field.FieldType, FixedStringLength(field))
            Next
        End Sub

        Private Function ReadElement(ByVal ElementType As Type, ByVal Current As Object, ByVal FixedLength As Integer) As Object
            If ElementType.IsArray Then
                Dim items As Array = DirectCast(Current, Array)
                Dim flat As Integer = 0
                For Each item As Object In items
                    Dim index() As Integer = New Integer(items.Rank - 1) {}
                    Dim rest As Integer = flat
                    For dimension As Integer = items.Rank - 1 To 0 Step -1
                        index(dimension) = items.GetLowerBound(dimension) + rest Mod items.GetLength(dimension)
                        rest \= items.GetLength(dimension)
                    Next
                    items.SetValue(ReadElement(ElementType.GetElementType(), item, FixedLength), index)
                    flat += 1
                Next
                Return items
            ElseIf ElementType Is GetType(String) Then
                If FixedLength >= 0 Then Return New String(BinaryReader.ReadChars(FixedLength))
                Dim length As Integer = BinaryReader.ReadInt16()
                Return New String(BinaryReader.ReadChars(length))
            ElseIf ElementType Is GetType(Boolean) Then
                Return BinaryReader.ReadInt16() <> 0
            ElseIf ElementType Is GetType(Byte) Then
                Return BinaryReader.ReadByte()
            ElseIf ElementType Is GetType(Char) Then
                Return BinaryReader.ReadChar()
            ElseIf ElementType Is GetType(Short) Then
                Return BinaryReader.ReadInt16()
            ElseIf ElementType Is GetType(Integer) Then
                Return BinaryReader.ReadInt32()
            ElseIf ElementType Is GetType(Long) Then
                Return BinaryReader.ReadInt64()
            ElseIf ElementType Is GetType(Single) Then
                Return BinaryReader.ReadSingle()
            ElseIf ElementType Is GetType(Double) Then
                Return BinaryReader.ReadDouble()
            ElseIf ElementType Is GetType(Date) Then
                Return Date.FromOADate(BinaryReader.ReadDouble())
            ElseIf ElementType Is GetType(Decimal) Then
                Dim result As Object = Nothing
                FileGetObjectArray(FileVariableType.Decimal, result)
                Return result
            Else
                Return ReadStructure(Current)
            End If
        End Function

        Private Function ReadStructure(ByVal Current As Object) As Object
            For Each field As System.Reflection.FieldInfo In Current.GetType().GetFields(System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.Public Or System.Reflection.BindingFlags.NonPublic)
                field.SetValue(Current, ReadElement(field.FieldType, field.GetValue(Current), FixedStringLength(field)))
            Next
            Return Current
        End Function

        Public Sub FileGetObject(ByRef Value As Object, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyReadAccess()

            If Mode = OpenMode.Random Then
                FileGetObjectRandom(Value, RecordNumber)
            Else 'If Mode = OpenMode.Binary
                FileGetObjectBinary(Value, RecordNumber)
            End If
        End Sub

        Private Sub FileGetObjectBinary(ByRef Value As Object, ByVal RecordNumber As Long)
            BeginRecord(RecordNumber)
            Dim descriptor As FileVariableType = CType(BinaryReader.ReadInt16, FileVariableType)
            If (descriptor And FileVariableType.Array) = FileVariableType.Array Then
                FileGetObjectArray(descriptor, Value)
            Else
                FileGetObjectVariable(descriptor, Value)
            End If
        End Sub

        Private Sub FileGetObjectRandom(ByRef Value As Object, ByVal RecordNumber As Long)
            BeginRecord(RecordNumber)
            Dim descriptor As FileVariableType = CType(BinaryReader.ReadInt16, FileVariableType)
            If (descriptor And FileVariableType.Array) = FileVariableType.Array Then
                FileGetObjectArray(descriptor, Value)
            Else
                FileGetObjectVariable(descriptor, Value)
            End If
        End Sub

        Private Sub FileGetObjectVariable(ByVal Type As FileVariableType, ByRef Value As Object)
            Select Case Type
                Case FileVariableType.DBNull ' 1
                    Value = DBNull.Value
                Case FileVariableType.Boolean ' 11 
                    Value = CBool(BinaryReader.ReadInt16)
                Case FileVariableType.Byte ' 17 
                    Value = BinaryReader.ReadByte
                Case FileVariableType.Char ' 18
                    Value = Strings.Chr(BinaryReader.ReadByte)
                Case FileVariableType.Short ' 2
                    Value = BinaryReader.ReadInt16
                Case FileVariableType.Integer ' 3 
                    Value = BinaryReader.ReadInt32
                Case FileVariableType.Long '20 
                    Value = BinaryReader.ReadInt64
                Case FileVariableType.Single '4 
                    Value = BinaryReader.ReadSingle
                Case FileVariableType.Double '5
                    Value = BinaryReader.ReadDouble
                Case FileVariableType.Decimal '14 
                    Dim dummy As Integer = BinaryReader.ReadInt16
                    Dim Scale As Byte = BinaryReader.ReadByte
                    Dim IsNegative As Boolean = BinaryReader.ReadByte <> 0
                    Dim Hi As Integer = BinaryReader.ReadInt32
                    Dim Low As Integer = BinaryReader.ReadInt32
                    Dim Mid As Integer = BinaryReader.ReadInt32

                    Value = New Decimal(Low, Mid, Hi, IsNegative, Scale)
                Case FileVariableType.Date ' 7 
                    Value = Date.FromOADate(BinaryReader.ReadDouble)
                Case FileVariableType.String ' 8 
                    Dim length as Integer = BinaryReader.ReadUInt16
                    Value = New String(BinaryReader.ReadChars(length))
                Case FileVariableType.Empty ' 0 
                    Value = Nothing
                Case Else
                    Throw New NullReferenceException()
            End Select
        End Sub

        Private Sub FileGetObjectArray(ByVal Type As FileVariableType, ByRef Value As Object)
            Dim elementType As FileVariableType = CType(Type And &H1FFF, FileVariableType)

            Select Case elementType
                Case FileVariableType.DBNull ' 1
                    Value = DBNull.Value
                Case FileVariableType.Boolean ' 11 
                    Value = CBool(BinaryReader.ReadInt16)
                Case FileVariableType.Byte ' 17 
                    Value = BinaryReader.ReadByte
                Case FileVariableType.Char ' 18
                    Value = Strings.Chr(BinaryReader.ReadByte)
                Case FileVariableType.Short ' 2
                    Value = BinaryReader.ReadInt16
                Case FileVariableType.Integer ' 3 
                    Value = BinaryReader.ReadInt32
                Case FileVariableType.Long '20 
                    Value = BinaryReader.ReadInt64
                Case FileVariableType.Single '4 
                    Value = BinaryReader.ReadSingle
                Case FileVariableType.Double '5
                    Value = BinaryReader.ReadDouble
                Case FileVariableType.Decimal '14 
                    Dim dummy As Integer = BinaryReader.ReadInt16
                    Dim Scale As Byte = BinaryReader.ReadByte
                    Dim IsNegative As Boolean = BinaryReader.ReadByte <> 0
                    Dim Hi As Integer = BinaryReader.ReadInt32
                    Dim Low As Integer = BinaryReader.ReadInt32
                    Dim Mid As Integer = BinaryReader.ReadInt32

                    Value = New Decimal(Low, Mid, Hi, IsNegative, Scale)
                Case FileVariableType.Date ' 7 
                    Value = Date.FromOADate(BinaryReader.ReadDouble)
                Case FileVariableType.String ' 8 
                    Value = BinaryReader.ReadString
                Case FileVariableType.Empty ' 0 
                    Value = Nothing
                Case Else
                    Throw New Exception("Variable uses an Automation type not supported in Visual Basic.")
            End Select
        End Sub

        Public Sub FilePutObjectVariable(ByVal Value As Object, ByVal Type As FileVariableType, ByVal PutDescriptor As Boolean, Optional ByVal StringIsFixedLength As Boolean = False)
            If PutDescriptor AndAlso Type <> FileVariableType.DBNull Then BinaryWriter.Write(CShort(Type))
            Select Case Type
                Case FileVariableType.DBNull
                    BinaryWriter.Write(1S)
                Case FileVariableType.Boolean
                    If Conversions.ToBoolean(Value) Then
                        BinaryWriter.Write(-1S)
                    Else
                        BinaryWriter.Write(0S)
                    End If
                Case FileVariableType.Byte
                    BinaryWriter.Write(DirectCast(Value, Byte))
                Case FileVariableType.Char
                    BinaryWriter.Write(DirectCast(Value, Char))
                Case FileVariableType.Short
                    BinaryWriter.Write(DirectCast(Value, Short))
                Case FileVariableType.Integer
                    BinaryWriter.Write(DirectCast(Value, Integer))
                Case FileVariableType.Long
                    BinaryWriter.Write(DirectCast(Value, Long))
                Case FileVariableType.Single
                    BinaryWriter.Write(DirectCast(Value, Single))
                Case FileVariableType.Double
                    BinaryWriter.Write(DirectCast(Value, Double))
                Case FileVariableType.Currency
                    BinaryWriter.Write(Decimal.ToOACurrency(DirectCast(Value, Decimal)))
                Case FileVariableType.Decimal
                    Dim dec As Decimal = DirectCast(Value, Decimal)
                    Dim bits() As Integer = Decimal.GetBits(dec)
                    Dim packed As Integer = bits(3)
                    Dim dummy As Short = 14
                    Dim Scale As Byte = CByte((packed >> 16) And &HFF)
                    Dim IsNegative As Byte
                    Dim Hi As Integer = bits(0)
                    Dim Low As Integer = bits(1)
                    Dim Mid As Integer = bits(2)

                    If (packed And (1 << 31)) <> 0 Then
                        IsNegative = 128
                    Else
                        IsNegative = 0
                    End If

                    BinaryWriter.Write(dummy)
                    BinaryWriter.Write(Scale)
                    BinaryWriter.Write(IsNegative)
                    BinaryWriter.Write(Hi)
                    BinaryWriter.Write(Low)
                    BinaryWriter.Write(Mid)
                    'Value = New Decimal(Low, Mid, Hi, IsNegative, Scale)
                Case FileVariableType.Date
                    BinaryWriter.Write(DirectCast(Value, Date).ToOADate)
                Case FileVariableType.String
                    Dim str As String = DirectCast(Value, String)
                    If StringIsFixedLength = False AndAlso (Mode <> OpenMode.Binary OrElse PutDescriptor) Then
                        Dim length As Short
                        If str Is Nothing Then
                            length = 0
                        ElseIf str.Length > Short.MaxValue Then
                            Throw New ArgumentException("String is too long") 'FIXME: Check error condition and message
                        Else
                            length = CShort(str.Length)
                        End If
                        BinaryWriter.Write(length)
                    End If
                        Writer.Write(str) 'Binary writer writes a length-prefixed string (and the length-prefix doesn't match VB's length prefix)
                Case FileVariableType.Empty
                        BinaryWriter.Write(0S)
                Case Else
                        Throw New Exception("Variable uses an Automation type not supported in Visual Basic.")
            End Select
        End Sub

        Public Sub FilePut(ByVal Value As Boolean, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Boolean, False)
        End Sub

        Public Sub FilePut(ByVal Value As Byte, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Byte, False)
        End Sub

        Public Sub FilePut(ByVal Value As Char, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Char, False)
        End Sub

        Public Sub FilePut(ByVal Value As Date, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Date, False)
        End Sub

        Public Sub FilePut(ByVal Value As Decimal, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Currency, False)
        End Sub

        Public Sub FilePut(ByVal Value As Double, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Double, False)
        End Sub

        Public Sub FilePut(ByVal Value As Integer, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Integer, False)
        End Sub

        Public Sub FilePut(ByVal Value As Long, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Long, False)
        End Sub

        Public Sub FilePut(ByVal Value As Short, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Short, False)
        End Sub

        Public Sub FilePut(ByVal Value As Single, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            BeginRecord(RecordNumber)
            FilePutObjectVariable(Value, FileVariableType.Single, False)
        End Sub

        Public Sub FilePut(ByVal Value As String, Optional ByVal RecordNumber As Long = -1, Optional ByVal StringIsFixedLength As Boolean = False)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()

            BeginRecord(RecordNumber)

            FilePutObjectVariable(Value, FileVariableType.String, False, StringIsFixedLength)
        End Sub

        Public Sub FilePut(ByVal Value As Array, Optional ByVal RecordNumber As Long = -1, Optional ByVal ArrayIsDynamic As Boolean = False, Optional ByVal StringIsFixedLength As Boolean = False)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()

            BeginRecord(RecordNumber)

            If ArrayIsDynamic Then
                FilePutDynamicArray(Value, StringIsFixedLength)
            Else
                FilePutStaticArray(Value, StringIsFixedLength)
            End If
        End Sub

        Private Sub FilePutDynamicArray(ByVal Value As Array, ByVal StringIsFixedLength As Boolean)
            FilePutArrayDescriptor(Value)
            FilePutStaticArray(Value, StringIsFixedLength)
        End Sub

        Private Sub FilePutArrayDescriptor(ByVal Value As Array)
            BinaryWriter.Write(CShort(Value.Rank))
            For i As Integer = 1 To Value.Rank
                BinaryWriter.Write(Value.GetLength(i - 1))
                BinaryWriter.Write(Value.GetLowerBound(i - 1))
            Next
        End Sub

        Private Function GetCOMTypeForValue(ByVal value As Object) As FileVariableType
            Dim tp As Type
            If value Is Nothing Then Return FileVariableType.Empty
            tp = value.GetType
            Select Case Type.GetTypeCode(tp)
                Case TypeCode.Boolean
                    Return FileVariableType.Boolean
                Case TypeCode.Byte
                    Return FileVariableType.Byte
                Case TypeCode.Char
                    Return FileVariableType.Char
                Case TypeCode.DateTime
                    Return FileVariableType.Date
                Case TypeCode.DBNull
                    Return FileVariableType.DBNull
                Case TypeCode.Decimal
                    Return FileVariableType.Decimal
                Case TypeCode.Double
                    Return FileVariableType.Double
                Case TypeCode.Empty
                    Return FileVariableType.Empty
                Case TypeCode.Int16
                    Return FileVariableType.Short
                Case TypeCode.Int32
                    Return FileVariableType.Integer
                Case TypeCode.Int64
                    Return FileVariableType.Long
                Case TypeCode.Object
                    If tp.IsArray Then
                        Return FileVariableType.Array Or GetCOMTypeForValue(tp.GetElementType)
                    Else
                        Throw New NotImplementedException
                    End If
                Case TypeCode.Single
                    Return FileVariableType.Single
                Case TypeCode.String
                    Return FileVariableType.String
                Case TypeCode.SByte
                    Throw New ArgumentException("'FilePutObject' of structure 'SByte' is not valid.")
                Case TypeCode.UInt16
                    Throw New ArgumentException("'FilePutObject' of structure 'UShort' is not valid.")
                Case TypeCode.UInt32
                    Throw New ArgumentException("'FilePutObject' of structure 'UInteger' is not valid.")
                Case TypeCode.UInt64
                    Throw New ArgumentException("'FilePutObject' of structure 'ULong' is not valid.")
                Case Else
                    Throw New NotImplementedException
            End Select
        End Function

        Private Sub FilePutStaticArray(ByVal Value As Array, ByVal StringIsFixedLength As Boolean)
            WriteElement(Value, Value.GetType(), -1)
        End Sub

        Public Sub FilePut(ByVal Value As System.ValueType, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            If Value Is Nothing Then Throw New NullReferenceException
            BeginRecord(RecordNumber)
            WriteStructure(Value)
        End Sub

        Private Sub FilePut(ByVal Value As Object, ByVal StringIsFixedLength As Boolean)
            If Value Is Nothing Then
                Throw New NotImplementedException
            Else
                Select Case Type.GetTypeCode(Value.GetType)
                    Case TypeCode.Boolean
                        FilePut(DirectCast(Value, Boolean))
                    Case TypeCode.Byte
                        FilePut(DirectCast(Value, Byte))
                    Case TypeCode.Char
                        FilePut(DirectCast(Value, Char))
                    Case TypeCode.DateTime
                        FilePut(DirectCast(Value, DateTime))
                    Case TypeCode.Decimal
                        FilePut(DirectCast(Value, Decimal))
                    Case TypeCode.Double
                        FilePut(DirectCast(Value, Double))
                    Case TypeCode.Int16
                        FilePut(DirectCast(Value, Short))
                    Case TypeCode.Int32
                        FilePut(DirectCast(Value, Integer))
                    Case TypeCode.Int64
                        FilePut(DirectCast(Value, Long))
                    Case TypeCode.Object
                        Throw New NotImplementedException
                    Case TypeCode.Single
                        FilePut(DirectCast(Value, Single))
                    Case TypeCode.String
                        FilePutObjectVariable(DirectCast(Value, String), FileVariableType.String, True, StringIsFixedLength)
                    Case TypeCode.DBNull
                        BinaryWriter.Write(1S)
                    Case TypeCode.SByte
                        Throw New ArgumentException("'FilePutObject' of structure 'SByte' is not valid.")
                    Case TypeCode.UInt16
                        Throw New ArgumentException("'FilePutObject' of structure 'UShort' is not valid.")
                    Case TypeCode.UInt32
                        Throw New ArgumentException("'FilePutObject' of structure 'UInteger' is not valid.")
                    Case TypeCode.UInt64
                        Throw New ArgumentException("'FilePutObject' of structure 'ULong' is not valid.")
                    Case Else
                        Throw New NotImplementedException
                End Select
            End If
        End Sub

        Public Sub FilePutObject(ByVal Value As Object, Optional ByVal RecordNumber As Long = -1)
            VerifyFileModes(OpenMode.Random, OpenMode.Binary)
            VerifyWriteAccess()
            If Value Is Nothing Then
                BinaryWriter.Write(0S)
            ElseIf TypeOf Value Is Array Then
                FilePut(CType(Value, Array), RecordNumber)
            Else
                BeginRecord(RecordNumber)
                'FilePut(Value, False)
                FilePutObjectVariable(Value, GetCOMTypeForValue(Value), True)
            End If
        End Sub

        Public Sub FileWidth(ByVal RecordWidth As Integer)
            If RecordWidth < 0 OrElse RecordWidth > MaxRecordWidth Then Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR5_Invalid_procedure_call)
            Me.RecordWidth = RecordWidth
        End Sub

        Private ReadOnly Property IsEOF() As Boolean
            Get
                Return Stream.Position >= Stream.Length
            End Get
        End Property

        Private Function NextChar() As Integer
            If Stream.Position >= Stream.Length Then Return -1
            Return Strings.AscW(BinaryReader.ReadChar())
        End Function

        Private Sub SkipLineBreak(ByVal ch As Integer)
            If ch = Strings.AscW(ControlChars.Cr) AndAlso BinaryReader.PeekChar() = Strings.AscW(ControlChars.Lf) Then BinaryReader.ReadChar()
        End Sub

        Private Function ReadItem(ByRef Quoted As Boolean) As String
            Quoted = False
            If IsEOF() Then Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR62_Input_past_end_of_file)

            Dim builder As New StringBuilder
            Dim ch As Integer = NextChar()
            While ch = Strings.AscW(" "c) OrElse ch = Strings.AscW(ControlChars.Tab)
                ch = NextChar()
            End While

            If ch = Strings.AscW(""""c) Then
                Quoted = True
                ch = NextChar()
                While ch <> -1 AndAlso ch <> Strings.AscW(""""c)
                    If ch <> 0 Then builder.Append(Strings.ChrW(ch))
                    ch = NextChar()
                End While
                ch = NextChar()
                While ch = Strings.AscW(" "c) OrElse ch = Strings.AscW(ControlChars.Tab)
                    ch = NextChar()
                End While
                While ch <> -1 AndAlso ch <> Strings.AscW(","c) AndAlso ch <> Strings.AscW(ControlChars.Cr) AndAlso ch <> Strings.AscW(ControlChars.Lf)
                    ch = NextChar()
                End While
                SkipLineBreak(ch)
                Return builder.ToString()
            End If

            While ch <> -1 AndAlso ch <> Strings.AscW(","c) AndAlso ch <> Strings.AscW(ControlChars.Cr) AndAlso ch <> Strings.AscW(ControlChars.Lf)
                If ch <> 0 Then builder.Append(Strings.ChrW(ch))
                ch = NextChar()
            End While
            SkipLineBreak(ch)
            Return builder.ToString().TrimEnd(" "c, ControlChars.Tab)
        End Function

        Private Function ReadStringRecord() As String
            Dim quoted As Boolean
            Return ReadItem(quoted)
        End Function

        Private Function ReadRecord() As String
            Dim quoted As Boolean
            Return ReadItem(quoted)
        End Function

        Private Function ParseRecord(ByVal record As String) As Object
            If record.Length = 0 Then
                Throw New IndexOutOfRangeException()
            ElseIf String.CompareOrdinal("#TRUE#", record) = 0 Then
                Return True
            ElseIf String.CompareOrdinal("#FALSE#", record) = 0 Then
                Return False
            ElseIf record.StartsWith("#ERROR") AndAlso record.EndsWith("#") Then
                Return Conversions.ToInteger(record.Substring(6, record.Length - 7))
            Else
                Return record
            End If
        End Function

        Public Sub Input(ByRef Value As Boolean)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            If Mode = OpenMode.Input Then
                Value = Conversions.ToBoolean(ParseRecord(ReadStringRecord))
            Else 'If Mode = OpenMode.Binary Then
                Value = Conversions.ToBoolean(ReadStringRecord())
            End If
        End Sub

        Public Sub Input(ByRef Value As Byte)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToByte(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Char)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToChar(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Date)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            If Mode = OpenMode.Input Then
                Value = Conversions.ToDate(ParseRecord(ReadStringRecord()))
            Else 'If Mode = OpenMode.Binary Then
                Value = Conversions.ToDate(ReadStringRecord())
            End If
        End Sub

        Public Sub Input(ByRef Value As Decimal)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToDecimal(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Double)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToDouble(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Integer)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToInteger(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Long)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToLong(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Object)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Dim quoted As Boolean
            Dim record As String = ReadItem(quoted)
            If quoted Then
                Value = record
            ElseIf record.Length = 0 Then
                If Mode = OpenMode.Input Then
                    Value = Nothing
                Else
                    Value = record
                End If
            ElseIf String.CompareOrdinal("#FALSE#", record) = 0 Then
                Value = False
            ElseIf String.CompareOrdinal("#TRUE#", record) = 0 Then
                Value = True
            ElseIf String.CompareOrdinal("#NULL#", record) = 0 Then
                Value = DBNull.Value
            ElseIf record.StartsWith("#ERROR ") AndAlso record.EndsWith("#") Then
                If Mode = OpenMode.Binary Then
                    Value = record
                Else
                    Value = Integer.Parse(record.Substring(7, record.Length - 8))
                End If
            ElseIf record.Length > 1 AndAlso record.StartsWith("#") AndAlso record.EndsWith("#") Then
                Value = Date.Parse(record.Substring(1, record.Length - 2), Globalization.CultureInfo.InvariantCulture)
            Else
                Value = record
            End If
        End Sub

        Public Sub Input(ByRef Value As Short)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToShort(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As Single)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = Conversions.ToSingle(ReadRecord())
        End Sub

        Public Sub Input(ByRef Value As String)
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()
            Value = ReadStringRecord()
        End Sub

        Public Function InputString(ByVal CharCount As Integer) As String
            If CharCount <= 0 AndAlso Mode <> OpenMode.Input AndAlso Mode <> OpenMode.Binary Then
                Throw New NullReferenceException()
            End If

            VerifyReadAccessWeirdly()
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            Dim chars As Char()
            chars = BinaryReader.ReadChars(CharCount)
            If chars.Length <> CharCount Then
                Throw New EndOfStreamException() 'TODO: Find exact message
            End If
            Dim str As New StringBuilder(CharCount)
            For i As Integer = 0 To chars.Length - 1
                If chars(i) <> Nothing Then str.Append(chars(i))
            Next
            Return str.ToString
        End Function

        Public Function LineInput() As String
            VerifyFileModes(OpenMode.Input, OpenMode.Binary)
            VerifyReadAccess()

            If IsEOF() Then Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR62_Input_past_end_of_file)

            Dim builder As New StringBuilder
            Dim ch as Char

            Try
                ch = BinaryReader.ReadChar()
                While ch <> CChar(Constants.vbCr) AndAlso ch <> CChar(Constants.vbLf)
                    If ch <> Nothing Then builder.Append(ch)
                    ch = BinaryReader.ReadChar()
                End While

                If ch = Conversions.ToChar(Constants.vbCr) AndAlso Strings.Chr(BinaryReader.PeekChar) = Conversions.ToChar(Constants.vbLf) Then
                    BinaryReader.ReadChar()
                End If
            Catch ex As EndOfStreamException
            End Try

            Return builder.ToString
        End Function

        Public Function Loc() As Long
            Select Case Mode
                Case OpenMode.Random
                    Return Stream.Position \ RecordLength
                Case OpenMode.Binary
                    Return Stream.Position
                Case Else
                    Return (Stream.Position + LocBlockSize - 1) \ LocBlockSize
            End Select
        End Function

        Public Sub Lock()
            Stream.Lock(0, Long.MaxValue)
        End Sub

        Public Sub Lock(ByVal Record As Long)
            Lock(Record, Record)
        End Sub

        Public Sub Lock(ByVal FromRecord As Long, ByVal ToRecord As Long)
            VerifyLockRange(FromRecord, ToRecord)
            Stream.Lock(LockOffset(FromRecord), LockLength(FromRecord, ToRecord))
        End Sub

        Private Sub VerifyLockRange(ByVal FromRecord As Long, ByVal ToRecord As Long)
            If FromRecord < 1 OrElse ToRecord < FromRecord Then Throw New ArgumentException("Argument 'Start' is not a valid value.")
        End Sub

        Private Function LockOffset(ByVal FromRecord As Long) As Long
            If Mode = OpenMode.Random Then Return (FromRecord - 1) * RecordLength
            Return FromRecord - 1
        End Function

        Private Function LockLength(ByVal FromRecord As Long, ByVal ToRecord As Long) As Long
            If Mode = OpenMode.Random Then Return (ToRecord - FromRecord + 1) * RecordLength
            Return ToRecord - FromRecord + 1
        End Function

        Public Function LOF() As Long
            Return Stream.Length
        End Function

        Private Sub EmitText(ByVal Text As String)
            If Text.Length = 0 Then Return
            Writer.Write(Text)
            Dim lastBreak As Integer = Text.LastIndexOf(ControlChars.Lf)
            If lastBreak >= 0 Then
                Column = Text.Length - lastBreak - 1
            Else
                Column += Text.Length
            End If
        End Sub

        Private Sub EmitSpaces(ByVal Count As Integer)
            If Count > 0 Then EmitText(New String(" "c, Count))
        End Sub

        Private Sub EmitNewLine()
            EmitText(Constants.vbCrLf)
        End Sub

        Private Function FormatPrintItem(ByVal item As Object) As String
            If item Is Nothing Then Return String.Empty
            Dim culture As Globalization.CultureInfo = Globalization.CultureInfo.CurrentCulture
            Select Case Convert.GetTypeCode(item)
                Case TypeCode.Boolean
                    Return If(DirectCast(item, Boolean), "True", "False")
                Case TypeCode.Char, TypeCode.String
                    Return item.ToString()
                Case TypeCode.DateTime
                    Return Conversions.ToString(DirectCast(item, Date))
                Case TypeCode.DBNull
                    Return "Null"
                Case TypeCode.Byte, TypeCode.SByte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32, TypeCode.Int64, TypeCode.UInt64, TypeCode.Single, TypeCode.Double, TypeCode.Decimal
                    Dim text As String = DirectCast(item, IConvertible).ToString(culture)
                    If Not text.StartsWith(culture.NumberFormat.NegativeSign) Then text = " " & text
                    Return text & " "
                Case Else
                    If TypeOf item Is ErrObject Then Return "Error " & DirectCast(item, ErrObject).Number.ToString(culture)
                    Throw New NotImplementedException("Can't write object of type: " & item.GetType().FullName)
            End Select
        End Function

        Private Sub AdvanceToTab(ByVal TabColumn As Integer)
            If TabColumn = TabNextZone Then
                EmitSpaces(PrintZoneWidth - Column Mod PrintZoneWidth)
                Return
            End If
            If TabColumn < 1 Then TabColumn = 1
            Dim target As Integer = TabColumn - 1
            If Column > target Then EmitNewLine()
            EmitSpaces(target - Column)
        End Sub

        Public Sub Print(ByVal ParamArray Output() As Object)
            VerifyFileModes(OpenMode.Append, OpenMode.Output)
            VerifyWriteAccess()
            Dim previousWasValue As Boolean = False
            For i As Integer = 0 To Output.Length - 1
                Dim item As Object = Output(i)
                If TypeOf item Is TabInfo Then
                    AdvanceToTab(DirectCast(item, TabInfo).Column)
                    previousWasValue = False
                ElseIf TypeOf item Is SpcInfo Then
                    EmitSpaces(DirectCast(item, SpcInfo).Count)
                    previousWasValue = False
                Else
                    If previousWasValue Then EmitSpaces(PrintZoneWidth - Column Mod PrintZoneWidth)
                    EmitText(FormatPrintItem(item))
                    previousWasValue = True
                End If
            Next
        End Sub

        Public Sub PrintLine(ByVal ParamArray Output() As Object)
            VerifyFileModes(OpenMode.Append, OpenMode.Output, OpenMode.Random)
            VerifyWriteAccess()
            Print(Output)
            EmitNewLine()
        End Sub

        Public Function Seek() As Long
            If Stream.Position = Long.MaxValue Then Return Long.MaxValue
            If Mode = OpenMode.Random Then Return Stream.Position \ RecordLength + 1
            Return Stream.Position + 1
        End Function

        Public Sub Seek(ByVal Position As Long)
            If Position < 1 Then Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR63_Bad_record_number)
            If Mode = OpenMode.Random Then
                Stream.Position = (Position - 1) * RecordLength
            Else
                Stream.Position = Position - 1
            End If
        End Sub

        Public Sub BeginRecord(ByVal RecordNumber As Long)
            If RecordNumber <> -1 Then
                If RecordNumber < 1 Then Throw New ArgumentException("Argument 'RecordNumber' is not a valid value.")
                Seek(RecordNumber)
            End If
            recordStart = Stream.Position
        End Sub

        Public Sub EndRecord()
            If Mode <> OpenMode.Random OrElse recordStart < 0 Then Return
            Dim start As Long = recordStart
            recordStart = -1
            If Stream.Position - start > RecordLength Then Throw Microsoft.VisualBasic.CompilerServices.ExceptionUtils.GetVBException(VBErrors.ERR59_Bad_record_length)
            Stream.Position = start + RecordLength
        End Sub

        Private Shared Function AnsiEncoding() As System.Text.Encoding
            Try
                If Environment.OSVersion.Platform = PlatformID.Win32NT Then Return System.Text.Encoding.GetEncoding(GetACP())
            Catch ex As Exception
            End Try
            Return System.Text.Encoding.Default
        End Function

        <System.Runtime.InteropServices.DllImport("kernel32.dll")> _
        Private Shared Function GetACP() As Integer
        End Function

        Public Sub Unlock()
            Stream.Unlock(0, Long.MaxValue)
        End Sub

        Public Sub Unlock(ByVal Record As Long)
            Unlock(Record, Record)
        End Sub

        Public Sub Unlock(ByVal FromRecord As Long, ByVal ToRecord As Long)
            VerifyLockRange(FromRecord, ToRecord)
            Stream.Unlock(LockOffset(FromRecord), LockLength(FromRecord, ToRecord))
        End Sub

        Public Sub Write(ByVal ParamArray Output() As Object)
            WriteInternal(",", Output)
        End Sub

        Private Function FormatWriteItem(ByVal item As Object) As String
            Dim invariant As Globalization.CultureInfo = Globalization.CultureInfo.InvariantCulture
            Select Case Convert.GetTypeCode(item)
                Case TypeCode.Boolean
                    Return If(DirectCast(item, Boolean), "#TRUE#", "#FALSE#")
                Case TypeCode.Char
                    Return item.ToString()
                Case TypeCode.String
                    Return """" & DirectCast(item, String).Replace("""", """""") & """"
                Case TypeCode.DateTime
                    Dim value As Date = DirectCast(item, Date)
                    Return "#" & value.ToString(If(value.TimeOfDay = TimeSpan.Zero, "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss"), invariant) & "#"
                Case TypeCode.DBNull
                    Return "#NULL#"
                Case TypeCode.Byte, TypeCode.SByte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32, TypeCode.Int64, TypeCode.UInt64, TypeCode.Single, TypeCode.Double, TypeCode.Decimal
                    Return DirectCast(item, IConvertible).ToString(invariant)
                Case Else
                    If TypeOf item Is ErrObject Then Return "#ERROR " & DirectCast(item, ErrObject).Number.ToString(invariant) & "#"
                    Throw New NotImplementedException("Can't write object of type: " & item.GetType().FullName)
            End Select
        End Function

        Private Sub WriteInternal(ByVal EndValue As String, ByVal ParamArray Output() As Object)
            VerifyFileModes(OpenMode.Append, OpenMode.Output)
            VerifyWriteAccess()

            For i As Integer = 0 To Output.Length - 1
                Dim item As Object = Output(i)
                If item Is Nothing Then
                    EmitText("#ERROR 448#")
                Else
                    If i > 0 Then EmitText(",")
                    EmitText(FormatWriteItem(item))
                End If
            Next
            EmitText(EndValue)
        End Sub

        Public Sub WriteLine(ByVal ParamArray Output() As Object)
            WriteInternal(Constants.vbCrLf, Output)
        End Sub
    End Class
End Namespace
