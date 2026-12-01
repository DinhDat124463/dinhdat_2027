Option Strict On

Imports System.Globalization
Imports System.Windows.Data

''' <summary>
''' Turns an employee id or agent name (string, or an XML attribute from the preview data) into its
''' <see cref="EmployeeDefinition"/>, so avatar templates can bind to its icon and colours.
''' </summary>
Public NotInheritable Class EmployeeLookupConverter
    Implements IValueConverter

    Public Function Convert(value As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object _
        Implements IValueConverter.Convert
        Dim node = TryCast(value, System.Xml.XmlNode)
        Dim key = If(node IsNot Nothing, node.Value, TryCast(value, String))
        Return EmployeeCatalog.Find(key)
    End Function

    Public Function ConvertBack(value As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object _
        Implements IValueConverter.ConvertBack
        Return Binding.DoNothing
    End Function
End Class
