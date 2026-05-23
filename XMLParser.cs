using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json; // ✅ Use System.Text.Json for serialization
using System.Xml.Linq;

public class XMLParser
{
    public static string ConvertXmlBodyToJson(string xmlData)
    {
        try
        {
            // Load XML into XDocument
            XDocument doc = XDocument.Parse(xmlData);

            // Define the namespace
            XNamespace ns = "http://www.emiratesid.ae/toolkit";

            // Find the <Body> element
            XElement bodyElement = doc.Descendants(ns + "Body").FirstOrDefault();
            if (bodyElement == null)
            {
                throw new Exception("Body element not found in the XML.");
            }

            // Remove namespace attributes
            foreach (var elem in bodyElement.DescendantsAndSelf())
            {
                elem.Attributes().Where(a => a.IsNamespaceDeclaration).Remove();
            }

            // Convert XML to structured dictionary
            var jsonObject = ConvertXElementToDictionary(bodyElement);

            // Serialize using System.Text.Json
            return JsonSerializer.Serialize(
                jsonObject,
                new JsonSerializerOptions { WriteIndented = true }
            );
        }
        catch (Exception ex)
        {
            return $"{{\"error\": \"{ex.Message}\"}}";
        }
    }

    private static object ConvertXElementToDictionary(XElement element)
    {
        // If the element has no children, return its text value
        if (!element.HasElements)
        {
            var value = string.IsNullOrWhiteSpace(element.Value) ? null : element.Value.Trim();
            // Convert value if the element name contains "Arabic"
            if (value != null && element.Name.LocalName.Contains("Arabic"))
            {
                return EncodingHelper.ConvertMisencodedArabic(value);
            }
            return value;
        }

        // Convert child elements into dictionary
        Dictionary<string, object> dict = new Dictionary<string, object>();

        foreach (var child in element.Elements())
        {
            string key = child.Name.LocalName;

            // Handle multiple elements with the same name
            if (dict.ContainsKey(key))
            {
                if (dict[key] is List<object> list)
                {
                    list.Add(ConvertXElementToDictionary(child));
                }
                else
                {
                    dict[key] = new List<object> { dict[key], ConvertXElementToDictionary(child) };
                }
            }
            else
            {
                dict[key] = ConvertXElementToDictionary(child);
            }
        }

        return dict;
    }

    public static Dictionary<string, string> ParseXML(string xml)
    {
        var result = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(xml))
        {
            return result;
        }

        try
        {
            XDocument doc = XDocument.Parse(xml) ?? throw new ArgumentException("Invalid XML");
            // Define the namespace
            XNamespace ns = "http://www.emiratesid.ae/toolkit";
            // Find the <Body> element
            XElement bodyElement = doc.Descendants(ns + "Body").FirstOrDefault();
            if (bodyElement == null)
            {
                throw new Exception("Body element not found in the XML.");
            }
            return result;
        }
        catch
        {
            return result;
        }
    }
}
