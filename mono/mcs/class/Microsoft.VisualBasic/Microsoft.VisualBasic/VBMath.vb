'
' VBMath.vb
'
' Author:
'   Chris J Breisch (cjbreisch@altavista.net) 
'   Francesco Delfino (pluto@tipic.com)
'   Mizrahi Rafael (rafim@mainsoft.com)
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

Namespace Microsoft.VisualBasic
    <StandardModule()> _
    Public NotInheritable Class VBMath

        ' Declarations
        ' Constructors
        ' Properties
        Private Const InitialSeed As Integer = &H50000
        Private Const Multiplier As Long = &H43FD43FDL
        Private Const Increment As Long = &HC39EC3L
        Private Const SeedMask As Long = &HFFFFFFL
        <ThreadStatic()> _
        Private Shared t_seed As Integer
        <ThreadStatic()> _
        Private Shared t_seeded As Boolean

        Private Shared Property m_seed() As Integer
            Get
                If Not t_seeded Then
                    t_seed = InitialSeed
                    t_seeded = True
                End If
                Return t_seed
            End Get
            Set(ByVal value As Integer)
                t_seed = value
                t_seeded = True
            End Set
        End Property

        Public Shared Function Rnd() As Single
            Return Rnd(1.0F)
        End Function

        Public Shared Function Rnd(ByVal Number As Single) As Single
            Dim seed As Integer = m_seed
            If Number <> 0.0F Then
                If Number < 0.0F Then
                    Dim bits As Long = BitConverter.ToInt32(BitConverter.GetBytes(Number), 0) And &HFFFFFFFFL
                    seed = CInt((bits + (bits \ &H1000000L)) And SeedMask)
                End If
                seed = CInt(((CLng(seed) * Multiplier) + Increment) And SeedMask)
            End If
            m_seed = seed
            Return CSng(seed) / 16777216.0F
        End Function

        Public Shared Sub Randomize()
            Randomize(CDbl(DateAndTime.Timer))
        End Sub

        Public Shared Sub Randomize(ByVal Number As Double)
            Dim high As Integer = BitConverter.ToInt32(BitConverter.GetBytes(Number), 4)
            high = ((high And &HFFFF) Xor (high >> 16)) << 8
            m_seed = (m_seed And &HFF0000FF) Or high
        End Sub
        ' Events
    End Class
End Namespace
