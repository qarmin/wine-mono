'
' Collection.vb
'
' Author:
'   Chris J Breisch (cjbreisch@altavista.net) 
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
Imports System
Imports System.Runtime.InteropServices
Imports System.Collections
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Globalization
Imports System.Runtime.Serialization

Namespace Microsoft.VisualBasic
    <DebuggerTypeProxy(GetType(Collection.CollectionDebugView))> _
    <Serializable()> _
    <DebuggerDisplay("Count = {Count}")> _
    Public NotInheritable Class Collection
        Implements ICollection
        Implements IList
        Implements ISerializable
        Implements IDeserializationCallback

        Private Shared ReadOnly Chr0 As Char = Convert.ToChar(0)
        Private Const CountKey As String = "Count"
        Private Const ValuesKey As String = "Values"
        Private Const KeysKey As String = "Keys"
        Private Const IndexRangeMessage As String = "Collection index must be in the range 1 to the size of the collection."
        Private Const InvalidIndexMessage As String = "Argument 'Index' is not a valid value."

        Private NotInheritable Class Node
            Public Value As Object
            Public Key As String
            Public Removed As Boolean
            Public NextAtRemoval As Node

            Public Sub New(ByVal value As Object, ByVal key As String)
                Me.Value = value
                Me.Key = key
            End Sub
        End Class

        Private NotInheritable Class KeyComparer
            Implements IEqualityComparer(Of String)

            Private Shared Function Trim(ByVal key As String) As String
                Dim nul As Integer = key.IndexOf(Chr0)
                If nul >= 0 Then Return key.Substring(0, nul)
                Return key
            End Function

            Public Function Equals1(ByVal x As String, ByVal y As String) As Boolean Implements IEqualityComparer(Of String).Equals
                Return CultureInfo.InvariantCulture.CompareInfo.Compare(Trim(x), Trim(y), CompareOptions.IgnoreCase) = 0
            End Function

            Public Function GetHashCode1(ByVal key As String) As Integer Implements IEqualityComparer(Of String).GetHashCode
                Return Trim(key).ToUpperInvariant().GetHashCode()
            End Function
        End Class

        Private m_Nodes As New List(Of Node)
        Private m_Keys As New Dictionary(Of String, Node)(New KeyComparer)
        Private m_SerializationInfo As SerializationInfo

        Public Sub New()
        End Sub

        Private Sub New(ByVal info As SerializationInfo, ByVal context As StreamingContext)
            m_SerializationInfo = info
        End Sub

        Private NotInheritable Class ForEachEnum
            Implements IEnumerator

            Private ReadOnly m_Col As Collection
            Private m_Started As Boolean
            Private m_Current As Node

            Public Sub New(ByVal col As Collection)
                m_Col = col
            End Sub

            Public Sub Reset() Implements IEnumerator.Reset
                m_Started = False
                m_Current = Nothing
            End Sub

            Public Function MoveNext() As Boolean Implements IEnumerator.MoveNext
                If Not m_Started Then
                    m_Started = True
                    m_Current = If(m_Col.m_Nodes.Count > 0, m_Col.m_Nodes(0), Nothing)
                ElseIf m_Current IsNot Nothing Then
                    Dim following As Node
                    If m_Current.Removed Then
                        following = m_Current.NextAtRemoval
                        While following IsNot Nothing AndAlso following.Removed
                            following = following.NextAtRemoval
                        End While
                    Else
                        Dim position As Integer = m_Col.m_Nodes.IndexOf(m_Current)
                        following = If(position + 1 < m_Col.m_Nodes.Count, m_Col.m_Nodes(position + 1), Nothing)
                    End If
                    m_Current = following
                End If
                Return m_Current IsNot Nothing
            End Function

            Public ReadOnly Property Current() As Object Implements IEnumerator.Current
                Get
                    If m_Current Is Nothing Then Return Nothing
                    Return m_Current.Value
                End Get
            End Property
        End Class

        Private ReadOnly Property IsReadOnly() As Boolean Implements IList.IsReadOnly
            Get
                Return False
            End Get
        End Property

        Private ReadOnly Property IsSynchronized() As Boolean Implements ICollection.IsSynchronized
            Get
                Return False
            End Get
        End Property

        Private ReadOnly Property SyncRoot() As Object Implements ICollection.SyncRoot
            Get
                Return Me
            End Get
        End Property

        Private ReadOnly Property IsFixedSize() As Boolean Implements IList.IsFixedSize
            Get
                Return False
            End Get
        End Property

        Public ReadOnly Property Count() As Integer
            Get
                Return m_Nodes.Count
            End Get
        End Property

        Private ReadOnly Property IList_Count() As Integer Implements ICollection.Count
            Get
                Return m_Nodes.Count
            End Get
        End Property

        Private Function NumericIndex(ByVal index As Object, ByRef result As Integer) As Boolean
            Select Case Type.GetTypeCode(index.GetType())
                Case TypeCode.Boolean
                    result = If(DirectCast(index, Boolean), -1, 0)
                Case TypeCode.Byte, TypeCode.SByte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32, TypeCode.Int64, TypeCode.UInt64, TypeCode.Single, TypeCode.Double, TypeCode.Decimal
                    Try
                        result = Convert.ToInt32(index)
                    Catch ex As OverflowException
                        result = Integer.MinValue
                    End Try
                Case Else
                    Return False
            End Select
            Return True
        End Function

        Private Function NodeAt(ByVal oneBasedIndex As Integer) As Node
            If oneBasedIndex < 1 OrElse oneBasedIndex > m_Nodes.Count Then
                Throw New IndexOutOfRangeException(IndexRangeMessage)
            End If
            Return m_Nodes(oneBasedIndex - 1)
        End Function

        <EditorBrowsable(EditorBrowsableState.Advanced)> _
        Default Public Overloads ReadOnly Property Item(ByVal Index As Object) As Object
            Get
                If Index Is Nothing Then Throw New IndexOutOfRangeException(IndexRangeMessage)
                Dim position As Integer
                If TypeOf Index Is String Then
                    Return Item(DirectCast(Index, String))
                ElseIf NumericIndex(Index, position) Then
                    Return NodeAt(position).Value
                End If
                Throw New ArgumentException(InvalidIndexMessage)
            End Get
        End Property

        Default Public Overloads ReadOnly Property Item(ByVal Index As Integer) As Object
            Get
                Return NodeAt(Index).Value
            End Get
        End Property

        Default Public Overloads ReadOnly Property Item(ByVal Key As String) As Object
            Get
                Dim found As Node = Nothing
                If Key Is Nothing OrElse Not m_Keys.TryGetValue(Key, found) Then
                    Throw New ArgumentException(InvalidIndexMessage)
                End If
                Return found.Value
            End Get
        End Property

        Private Property IList_Item(ByVal index As Integer) As Object Implements IList.Item
            Get
                If index < 0 AndAlso m_Nodes.Count > 0 Then index = 0
                If index > m_Nodes.Count - 1 OrElse index < 0 Then
                    Throw New ArgumentOutOfRangeException("Index")
                End If
                Return m_Nodes(index).Value
            End Get
            Set(ByVal Value As Object)
                If index < 0 AndAlso m_Nodes.Count > 0 Then index = 0
                If index > m_Nodes.Count - 1 OrElse index < 0 Then
                    Throw New ArgumentOutOfRangeException("Index")
                End If
                m_Nodes(index).Value = Value
            End Set
        End Property

        Friend Function IndexOf(ByVal value As Object) As Integer Implements IList.IndexOf
            For i As Integer = 0 To m_Nodes.Count - 1
                Dim candidate As Object = m_Nodes(i).Value
                If candidate Is value Then Return i
                If candidate IsNot Nothing AndAlso value IsNot Nothing AndAlso candidate.GetType() Is value.GetType() AndAlso Object.Equals(candidate, value) Then
                    Return i
                End If
            Next
            Return -1
        End Function

        Public Function Contains(ByVal Key As String) As Boolean
            If Key Is Nothing Then Throw New ArgumentException("Argument 'Key' is not a valid value.")
            Return m_Keys.ContainsKey(Key)
        End Function

        Private Function IListContains(ByVal value As Object) As Boolean Implements IList.Contains
            Return IndexOf(value) <> -1
        End Function

        Public Sub Clear()
            For Each node As Node In m_Nodes
                node.Removed = True
            Next
            m_Nodes.Clear()
            m_Keys.Clear()
        End Sub

        Private Sub IList_Clear() Implements IList.Clear
            Clear()
        End Sub

        Private Sub RemoveNodeAt(ByVal zeroBasedIndex As Integer)
            Dim node As Node = m_Nodes(zeroBasedIndex)
            node.Removed = True
            node.NextAtRemoval = If(zeroBasedIndex + 1 < m_Nodes.Count, m_Nodes(zeroBasedIndex + 1), Nothing)
            m_Nodes.RemoveAt(zeroBasedIndex)
            If node.Key IsNot Nothing Then m_Keys.Remove(node.Key)
        End Sub

        Public Overloads Sub Remove(ByVal Key As String)
            Dim found As Node = Nothing
            If Key Is Nothing OrElse Not m_Keys.TryGetValue(Key, found) Then
                Throw New ArgumentException("Argument 'Key' is not a valid value.")
            End If
            RemoveNodeAt(m_Nodes.IndexOf(found))
        End Sub

        Public Overloads Sub Remove(ByVal Index As Integer)
            NodeAt(Index)
            RemoveNodeAt(Index - 1)
        End Sub

        Private Overloads Sub Remove(ByVal value As Object) Implements IList.Remove
            Dim position As Integer = IndexOf(value)
            If position <> -1 Then RemoveNodeAt(position)
        End Sub

        Private Sub RemoveAt(ByVal index As Integer) Implements IList.RemoveAt
            If index + 1 > m_Nodes.Count OrElse (index = -1 AndAlso m_Nodes.Count = 0) Then
                Throw New ArgumentOutOfRangeException("Index")
            End If
            RemoveNodeAt(If(index = -1, 0, index))
        End Sub

        Private Sub Insert(ByVal index As Integer, ByVal value As Object) Implements IList.Insert
            If index < 0 OrElse index > m_Nodes.Count Then
                Throw New ArgumentOutOfRangeException("Index")
            End If
            m_Nodes.Insert(index, New Node(value, Nothing))
        End Sub

        Private Function IList_Add(ByVal value As Object) As Integer Implements IList.Add
            m_Nodes.Add(New Node(value, Nothing))
            Return m_Nodes.Count - 1
        End Function

        Public Sub Add(ByVal Item As Object, _
                        Optional ByVal Key As String = Nothing, _
                        Optional ByVal Before As Object = Nothing, _
                        Optional ByVal After As Object = Nothing)

            If Before IsNot Nothing AndAlso After IsNot Nothing Then
                Throw New ArgumentException("'Before' and 'After' arguments cannot be combined.")
            End If
            If Key IsNot Nothing AndAlso m_Keys.ContainsKey(Key) Then
                Throw New ArgumentException("Add failed. Duplicate key value supplied.")
            End If

            Dim insertAt As Integer = m_Nodes.Count
            If Before IsNot Nothing Then
                insertAt = ResolvePosition(Before, "Before", 1) - 1
            ElseIf After IsNot Nothing Then
                insertAt = ResolvePosition(After, "After", 0)
            End If

            Dim node As New Node(Item, Key)
            m_Nodes.Insert(insertAt, node)
            If Key IsNot Nothing Then m_Keys.Add(Key, node)
        End Sub

        Private Function ResolvePosition(ByVal reference As Object, ByVal argumentName As String, ByVal lowest As Integer) As Integer
            Dim position As Integer
            If TypeOf reference Is String Then
                Dim found As Node = Nothing
                If Not m_Keys.TryGetValue(DirectCast(reference, String), found) Then
                    Throw New ArgumentException("Argument '" + argumentName + "' is not a valid value.")
                End If
                position = m_Nodes.IndexOf(found) + 1
            ElseIf TypeOf reference Is Boolean Then
                Throw New ArgumentOutOfRangeException("Index")
            ElseIf NumericIndex(reference, position) Then
                ' Before may name the position just past the end, like the Framework
                If position < lowest OrElse position > m_Nodes.Count + If(lowest = 1, 1, 0) Then
                    Throw New ArgumentOutOfRangeException("Index")
                End If
            Else
                Throw New ArgumentException("Argument '" + argumentName + "' is not a valid value.")
            End If
            Return position
        End Function

        Private Sub CopyTo(ByVal array As System.Array, ByVal index As Integer) Implements ICollection.CopyTo
            If array Is Nothing Then
                Throw New ArgumentNullException("Argument 'array' is Nothing.")
            End If
            If array.Rank > 1 Then
                Throw New ArgumentException("Argument 'array' cannot be a multi-dimensional array.")
            End If
            If index < 0 OrElse (m_Nodes.Count > 0 AndAlso index >= array.Length) OrElse m_Nodes.Count > array.Length - index Then
                Throw New ArgumentException("Argument 'index' is not a valid value.")
            End If
            For i As Integer = 0 To m_Nodes.Count - 1
                array.SetValue(m_Nodes(i).Value, i + index)
            Next
        End Sub

        Private Function IEnumerable_GetEnumerator() As IEnumerator Implements IEnumerable.GetEnumerator
            Return New ForEachEnum(Me)
        End Function

        Public Function GetEnumerator() As IEnumerator
            Return IEnumerable_GetEnumerator()
        End Function

        <System.Security.SecurityCritical()> _
        Private Sub GetObjectData(ByVal info As SerializationInfo, ByVal context As StreamingContext) Implements ISerializable.GetObjectData
            Dim values(m_Nodes.Count - 1) As Object
            Dim keys(m_Nodes.Count - 1) As String
            For i As Integer = 0 To m_Nodes.Count - 1
                values(i) = m_Nodes(i).Value
                keys(i) = m_Nodes(i).Key
            Next
            info.AddValue(CountKey, m_Nodes.Count)
            info.AddValue(ValuesKey, values, GetType(Object()))
            info.AddValue(KeysKey, keys, GetType(String()))
        End Sub

        Private Sub OnDeserialization(ByVal sender As Object) Implements IDeserializationCallback.OnDeserialization
            If m_SerializationInfo Is Nothing Then Return
            Dim values As Object() = DirectCast(m_SerializationInfo.GetValue(ValuesKey, GetType(Object())), Object())
            Dim keys As String() = DirectCast(m_SerializationInfo.GetValue(KeysKey, GetType(String())), String())
            m_SerializationInfo = Nothing
            For i As Integer = 0 To values.Length - 1
                Dim node As New Node(values(i), keys(i))
                m_Nodes.Add(node)
                If node.Key IsNot Nothing Then m_Keys.Add(node.Key, node)
            Next
        End Sub

        Friend Class CollectionDebugView
        End Class
    End Class
End Namespace
