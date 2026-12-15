Imports System
Imports System.Globalization
Imports System.Runtime.InteropServices
Imports System.Text
Imports Microsoft.VisualBasic.CompilerServices

Namespace Microsoft.VisualBasic
    Friend NotInheritable Class StringConversion
        Private Const MapHalfWidth As Integer = &H400000
        Private Const MapFullWidth As Integer = &H800000
        Private Const MapHiragana As Integer = &H100000
        Private Const MapKatakana As Integer = &H200000
        Private Const MapSimplifiedChinese As Integer = &H2000000
        Private Const MapTraditionalChinese As Integer = &H4000000
        Private Const CaseMask As VbStrConv = VbStrConv.ProperCase
        Private Const KnownBits As VbStrConv = VbStrConv.ProperCase Or VbStrConv.Wide Or VbStrConv.Narrow Or VbStrConv.Katakana Or VbStrConv.Hiragana Or VbStrConv.SimplifiedChinese Or VbStrConv.TraditionalChinese Or VbStrConv.LinguisticCasing
        Private Const LanguageMask As Integer = &H3FF
        Private Const JapaneseLanguage As Integer = &H11
        Private Const ChineseLanguage As Integer = &H4
        Private Const KoreanLanguage As Integer = &H12

        <DllImport("kernel32", CharSet:=CharSet.Unicode, EntryPoint:="LCMapStringW", SetLastError:=True)>
        Private Shared Function LCMapString(ByVal locale As Integer, ByVal flags As Integer, ByVal source As String, ByVal sourceLength As Integer, ByVal destination As StringBuilder, ByVal destinationLength As Integer) As Integer
        End Function

        Private Sub New()
        End Sub

        Private Shared Function InvalidConversion() As ArgumentException
            Return New ArgumentException("Argument 'Conversion' is not valid.")
        End Function

        Private Shared Function MapString(ByVal text As String, ByVal locale As Integer, ByVal flags As Integer) As String
            If text.Length = 0 Then Return text
            Dim buffer As New StringBuilder(text.Length * 2)
            Dim length As Integer = LCMapString(locale, flags, text, text.Length, buffer, buffer.Capacity)
            If length = 0 Then Throw New ArgumentException(Utils.GetResourceString("Argument_InvalidValue1", "Conversion"))
            Return buffer.ToString(0, length)
        End Function

        Private Shared Function ProperCase(ByVal text As String, ByVal culture As CultureInfo) As String
            Dim chars() As Char = text.ToCharArray()
            Dim inWord As Boolean = False
            For i As Integer = 0 To chars.Length - 1
                If Char.IsLetter(chars(i)) OrElse chars(i) = "'"c OrElse Char.IsDigit(chars(i)) Then
                    chars(i) = If(inWord, culture.TextInfo.ToLower(chars(i)), culture.TextInfo.ToUpper(chars(i)))
                    inWord = True
                Else
                    inWord = False
                End If
            Next
            Return New String(chars)
        End Function

        Friend Shared Function Convert(ByVal str As String, ByVal conversion As VbStrConv, ByVal localeId As Integer) As String
            If str Is Nothing Then Throw New ArgumentNullException("str")
            If conversion < 0 OrElse (conversion And Not KnownBits) <> 0 Then Throw InvalidConversion()
            Dim wide As Boolean = (conversion And VbStrConv.Wide) <> 0
            Dim narrow As Boolean = (conversion And VbStrConv.Narrow) <> 0
            Dim katakana As Boolean = (conversion And VbStrConv.Katakana) <> 0
            Dim hiragana As Boolean = (conversion And VbStrConv.Hiragana) <> 0
            Dim simplified As Boolean = (conversion And VbStrConv.SimplifiedChinese) <> 0
            Dim traditional As Boolean = (conversion And VbStrConv.TraditionalChinese) <> 0
            If (wide AndAlso narrow) OrElse (katakana AndAlso hiragana) OrElse (simplified AndAlso traditional) Then Throw InvalidConversion()
            If (conversion And VbStrConv.LinguisticCasing) <> 0 AndAlso (conversion And CaseMask) = 0 Then
                Throw New ArgumentException("'StrConv.LinguisticCasing' requires 'StrConv.LowerCase' or 'StrConv.UpperCase'.")
            End If

            Dim culture As CultureInfo = If(localeId = 0, CultureInfo.CurrentCulture, New CultureInfo(localeId))
            Dim language As Integer = culture.LCID And LanguageMask
            Dim flags As Integer = 0
            If wide OrElse narrow Then
                If language <> JapaneseLanguage AndAlso language <> ChineseLanguage AndAlso language <> KoreanLanguage Then
                    Throw New ArgumentException("VbStrConv.Wide and VbStrConv.Narrow are not applicable to the locale specified.")
                End If
                flags = flags Or If(wide, MapFullWidth, MapHalfWidth)
            End If
            If katakana OrElse hiragana Then
                If language <> JapaneseLanguage Then Throw New ArgumentException("This system does not contain support for the Japanese locale.")
                flags = flags Or If(katakana, MapKatakana, MapHiragana)
            End If
            If simplified Then flags = flags Or MapSimplifiedChinese
            If traditional Then flags = flags Or MapTraditionalChinese

            Dim result As String = str
            If flags <> 0 Then result = MapString(result, culture.LCID, flags)
            Select Case conversion And CaseMask
                Case VbStrConv.Uppercase : result = culture.TextInfo.ToUpper(result)
                Case VbStrConv.Lowercase : result = culture.TextInfo.ToLower(result)
                Case VbStrConv.ProperCase : result = ProperCase(result, culture)
            End Select
            Return result
        End Function
    End Class
End Namespace
