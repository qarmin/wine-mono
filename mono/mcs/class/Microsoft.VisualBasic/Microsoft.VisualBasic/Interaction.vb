'
' Interaction.vb
'
' Author:
'   Mizrahi Rafael (rafim@mainsoft.com)
'   Guy Cohen (guyc@mainsoft.com)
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
Imports Microsoft.VisualBasic.CompilerServices
#If TARGET_JVM = False Then 'Win32,Windows.Forms Not Supported by Grasshopper
Imports Microsoft.Win32
#If Not MOONLIGHT Then
Imports System.Windows.Forms
Imports System.Drawing
Imports System.Runtime.InteropServices
#End If
#End If

Namespace Microsoft.VisualBasic
    <StandardModule()> _
    Partial Public NotInheritable Class Interaction

#If Not MOONLIGHT Then
        Public Shared Sub Beep()
            'TODO: OS Specific
            ' Removed Throw exception, as it does not really harm that the beep does not work.
        End Sub

#End If
        Public Shared Function CallByName(ByVal ObjectRef As Object, ByVal ProcName As String, ByVal UseCallType As Microsoft.VisualBasic.CallType, ByVal ParamArray Args() As Object) As Object
            Return Versioned.CallByName(ObjectRef, ProcName, UseCallType, Args)
        End Function

        Public Shared Function Choose(ByVal Index As Double, ByVal ParamArray Choice() As Object) As Object

            If (Choice.Rank <> 1) Then
                Throw New ArgumentException
            End If

            'FIXME: why Index is Double, while an Index of an Array is Integer ?
            Dim IntIndex As Integer
            IntIndex = CInt(Conversion.Fix(Index))
            Dim ChoiceIndex As Integer = IntIndex - 1

            If ((IntIndex >= 1) And (ChoiceIndex <= Information.UBound(Choice))) Then
                Return Choice(ChoiceIndex)
            Else
                Return Nothing
            End If
        End Function
#If Not MOONLIGHT Then
        Public Shared Function Command() As String
            Dim args() As String = Environment.GetCommandLineArgs()
            If args.Length < 2 Then Return String.Empty
            Return String.Join(" ", args, 1, args.Length - 1)
        End Function
        Public Shared Function CreateObject(ByVal ProgId As String, Optional ByVal ServerName As String = "") As Object
            'Creates local or remote COM2 objects.  Should not be used to create COM+ objects.
            'Applications that need to be STA should set STA either on their Sub Main via STAThreadAttribute
            'or through Thread.CurrentThread.ApartmentState - the VB runtime will not change this.
            'DO NOT SET THREAD STATE - Thread.CurrentThread.ApartmentState = ApartmentState.STA

            Dim t As Type

            If ProgId.Length = 0 Then
                Throw New Exception("Cannot create ActiveX component.")
            End If

            If ServerName Is Nothing OrElse ServerName.Length = 0 Then
                ServerName = Nothing
            Else
                'Does the ServerName match the MachineName?
                If String.Equals(Environment.MachineName, ServerName, StringComparison.OrdinalIgnoreCase) Then
                    ServerName = Nothing
                End If
            End If

            Try
                If ServerName Is Nothing Then
                    t = Type.GetTypeFromProgID(ProgId)
                Else
                    t = Type.GetTypeFromProgID(ProgId, ServerName, True)
                End If

                Return System.Activator.CreateInstance(t)
            Catch e As System.Runtime.InteropServices.COMException
                If e.ErrorCode = &H800706BA Then                    '&H800706BA = The RPC Server is unavailable
                    Throw New Exception("The remote server machine does not exist or is unavailable.")
                Else
                    Throw New Exception("Cannot create ActiveX component.")
                End If
            Catch ex As StackOverflowException
                Throw ex
            Catch ex As OutOfMemoryException
                Throw ex
            Catch e As Exception
                Throw New Exception("Cannot create ActiveX component.")
            End Try
        End Function
        Private Shared Sub CheckSettingPath(ByVal ParamArray parts() As String)
            For Each part As String In parts
                If part Is Nothing OrElse part.Length = 0 Then Throw New ArgumentException("Argument 'Path' is Nothing or empty.")
            Next
        End Sub

        Public Shared Sub DeleteSetting(ByVal AppName As String, Optional ByVal Section As String = Nothing, Optional ByVal Key As String = Nothing)

#If TARGET_JVM = False Then

            CheckSettingPath(AppName)
            Dim rkey As RegistryKey
            rkey = Registry.CurrentUser
            rkey = rkey.OpenSubKey("Software\VB and VBA Program Settings\", true)
            If Section Is Nothing Then
                rkey.DeleteSubKeyTree(AppName)
            Else
                rkey = rkey.OpenSubKey(AppName, true)
                If rkey Is Nothing Then Throw New ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Section"))
                If Key Is Nothing Then
                    rkey.DeleteSubKeyTree(Section)
                Else
                    rkey = rkey.OpenSubKey(Section, true)
                    If rkey Is Nothing Then Throw New ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Section"))
                    rkey.DeleteValue(Key)
                End If
            End If

            'Closes the key and flushes it to disk if the contents have been modified.
            rkey.Close()
#Else
            Throw New NotImplementedException
#End If
        End Sub
        Private Const MaxEnvironIndex As Integer = 255

        <DllImport("kernel32", CharSet:=CharSet.Unicode)>
        Private Shared Function GetEnvironmentStringsW() As IntPtr
        End Function

        <DllImport("kernel32", CharSet:=CharSet.Unicode)>
        Private Shared Function FreeEnvironmentStringsW(ByVal block As IntPtr) As Boolean
        End Function

        Public Shared Function Environ(ByVal Expression As Integer) As String
            If Expression <= 0 OrElse Expression > MaxEnvironIndex Then
                Throw New ArgumentException("Argument 'Expression' must be within the range 1 to 255.")
            End If
            Dim block As IntPtr = GetEnvironmentStringsW()
            Try
                Dim position As Integer = 0
                For index As Integer = 1 To Expression
                    Dim entry As String = Marshal.PtrToStringUni(New IntPtr(block.ToInt64() + position * 2))
                    If entry.Length = 0 Then Return ""
                    If index = Expression Then Return entry
                    position += entry.Length + 1
                Next
            Finally
                FreeEnvironmentStringsW(block)
            End Try
            Return ""
        End Function

        Public Shared Function Environ(ByVal Expression As String) As String
            If Expression Is Nothing OrElse Expression.Length = 0 Then
                Throw New ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Expression"))
            End If
            Return Environment.GetEnvironmentVariable(Expression)
        End Function

        <MonoLimitation("If this function is used the assembly have to be recompiled when you switch platforms.")> _
        Public Shared Function GetAllSettings(ByVal AppName As String, ByVal Section As String) As String(,)

#If TARGET_JVM = False Then

            CheckSettingPath(AppName, Section)

            Dim res_setting(,) As String
            Dim index, elm_count As Integer
            Dim regk As RegistryKey
            Dim arr_str() As String

            regk = Registry.CurrentUser
            Try
                ''TODO: original dll set/get settings from this path
                regk = regk.OpenSubKey("Software\VB and VBA Program Settings\" + AppName)
                regk = regk.OpenSubKey(Section)
            Catch ex As Exception
                Return Nothing
            End Try
            If (regk Is Nothing) Then
                Return Nothing
            Else
                elm_count = regk.ValueCount
                If elm_count = 0 Then Return Nothing
            End If

            ReDim arr_str(elm_count)
            ReDim res_setting(elm_count - 1, 1)
            arr_str = regk.GetValueNames()
            For index = 0 To elm_count - 1
                res_setting(index, 0) = arr_str(index)
                res_setting(index, 1) = Interaction.GetSetting(AppName, Section, arr_str(index))
            Next
            Return res_setting

#Else
            Throw New NotImplementedException
#End If
        End Function
        Public Shared Function GetObject(Optional ByVal PathName As String = Nothing, Optional ByVal [Class] As String = Nothing) As Object
            Try
                If PathName IsNot Nothing AndAlso PathName.Length > 0 Then Return Marshal.BindToMoniker(PathName)
                If [Class] IsNot Nothing AndAlso [Class].Length > 0 Then Return Marshal.GetActiveObject([Class])
            Catch ex As Exception
            End Try
            Throw New Exception("Cannot create ActiveX component.")
        End Function
        Public Shared Function GetSetting(ByVal AppName As String, ByVal Section As String, ByVal Key As String, Optional ByVal [Default] As String = "") As String
#If TARGET_JVM = False Then
            Dim rkey As RegistryKey
            Dim ret As Object
            CheckSettingPath(AppName, Section, Key)
            If ([Default] Is Nothing) Then
                [Default] = ""
            End If
            rkey = Registry.CurrentUser
            rkey = rkey.OpenSubKey("Software\VB and VBA Program Settings\" + AppName)
            If (rkey Is Nothing) Then
                Return [Default]
            End If
            rkey = rkey.OpenSubKey(Section)
            If (rkey Is Nothing) Then
                Return [Default]
            End If

            ret = rkey.GetValue(Key, CObj([Default]))
            If (ret Is Nothing) Then
                Return Nothing
            End If
            Return ret.ToString
#Else
            Throw New NotImplementedException
#End If
        End Function
#End If
        Public Shared Function IIf(ByVal Expression As Boolean, ByVal TruePart As Object, ByVal FalsePart As Object) As Object
            If Expression Then
                Return TruePart
            Else
                Return FalsePart
            End If
        End Function

#If Not MOONLIGHT Then
#If TARGET_JVM = False Then
        Class InputForm
            Inherits Form
            Dim bok As Button
            Dim bcancel As Button
            Dim entry As TextBox
            Dim result As String
            Dim cprompt As TextBox

            Public Sub New(ByVal Prompt As String, Optional ByVal Title As String = "", Optional ByVal DefaultResponse As String = "", Optional ByVal XPos As Integer = -1, Optional ByVal YPos As Integer = -1)
                SuspendLayout()

                Text = Title
                ClientSize = New Size(400, 120)

                bok = New Button()
                bok.Text = "OK"

                bcancel = New Button()
                bcancel.Text = "Cancel"

                entry = New TextBox()
                entry.Text = DefaultResponse
                result = DefaultResponse

                cprompt = New TextBox
                cprompt.Text = Prompt

                AddHandler bok.Click, AddressOf ok_Click
                AddHandler bcancel.Click, AddressOf cancel_Click

                bok.Location = New Point(ClientSize.Width - bok.ClientSize.Width - 8, 8)
                bcancel.Location = New Point(bok.Location.X, 8 + bok.ClientSize.Height + 8)
                entry.Location = New Point(8, 80)
                entry.ClientSize = New Size(ClientSize.Width - 28, entry.ClientSize.Height)
                cprompt.Location = New Point(8, 8)
                cprompt.BorderStyle = BorderStyle.None
                cprompt.ReadOnly = True
                cprompt.Multiline = True
                cprompt.Size = New Size(bok.Left - 2 * 8, entry.Top - 2 * 8)

                Me.FormBorderStyle = Windows.Forms.FormBorderStyle.FixedDialog
                Me.MinimizeBox = False
                Me.MaximizeBox = False

                Me.AcceptButton = bok
                Me.CancelButton = bcancel

                Controls.Add(entry) ' Initial focus
                Controls.Add(bok)
                Controls.Add(bcancel)
                Controls.Add(cprompt)
                ResumeLayout(False)
            End Sub

            Public Function Run() As String
                If Me.ShowDialog = Windows.Forms.DialogResult.OK Then
                    Return result
                Else
                    Return String.Empty
                End If
            End Function

            Private Sub ok_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
                result = entry.Text
                Me.DialogResult = Windows.Forms.DialogResult.OK
            End Sub

            Private Sub cancel_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
                Me.DialogResult = Windows.Forms.DialogResult.Cancel
            End Sub
        End Class
#End If

#End If
        Public Shared Function Partition(ByVal Number As Long, ByVal Start As Long, ByVal [Stop] As Long, ByVal Interval As Long) As String

            If Start < 0 Then Throw New System.ArgumentException("Argument 'Start' is not a valid value.")
            If [Stop] <= Start Then Throw New System.ArgumentException("Argument 'Stop' is not a valid value.")
            If Interval < 1 Then Throw New System.ArgumentException("Argument 'Interval' is not a valid value.")

            Dim lowerText, upperText As String
            Dim lower, upper As Long
            Dim width As Integer = Conversions.ToString([Stop] + 1).Length

            If Number < Start Then
                lowerText = ""
                upperText = Conversions.ToString(Start - 1)
            ElseIf Number > [Stop] Then
                lowerText = Conversions.ToString([Stop] + 1)
                upperText = ""
            Else
                If Interval = 1 Then
                    lower = Number
                Else
                    lower = ((Number - Start) \ Interval) * Interval + Start
                End If
                upper = lower + Interval - 1
                If upper > [Stop] Then upper = [Stop]
                lowerText = Conversions.ToString(lower)
                upperText = Conversions.ToString(upper)
            End If

            Return lowerText.PadLeft(width) + ":" + upperText.PadLeft(width)
        End Function
#If Not MOONLIGHT Then
        Public Shared Sub SaveSetting(ByVal AppName As String, ByVal Section As String, ByVal Key As String, ByVal Setting As String)

#If TARGET_JVM = False Then

            CheckSettingPath(AppName, Section, Key)
            Dim rkey As RegistryKey
            rkey = Registry.CurrentUser
            rkey = rkey.CreateSubKey("Software\VB and VBA Program Settings\" + AppName)
            rkey = rkey.CreateSubKey(Section)
            rkey.SetValue(Key, Setting)
            'Closes the key and flushes it to disk if the contents have been modified.
            rkey.Close()
#Else
            Throw New NotImplementedException
#End If
        End Sub
#End If
        Public Shared Function Switch(ByVal ParamArray VarExpr() As Object) As Object
            Dim i As Integer
            If VarExpr Is Nothing Then
                Return Nothing
            End If

            If Not (VarExpr.Length Mod 2 = 0) Then
                Throw New System.ArgumentException("Argument 'VarExpr' is not a valid value.")
            End If
            For i = 0 To VarExpr.Length - 2 Step 2
                If Conversions.ToBoolean(VarExpr(i)) Then Return VarExpr(i + 1)
            Next
            Return Nothing
        End Function

    End Class
End Namespace
