using System.Globalization;

namespace System.Runtime.Serialization
{
	static partial class SR
	{
		internal static string GetString(string name, params object[] args)
		{
			return GetString (CultureInfo.InvariantCulture, name, args);
		}

		internal static string GetString(CultureInfo culture, string name, params object[] args)
		{
			return string.Format (culture, name, args);
		}

		internal static string GetString(string name)
		{
			return name;
		}

		internal static string GetString(CultureInfo culture, string name)
		{
			return name;
		}

#region MissingInStrings.txt

//
// This was retrieved as follows:
//
// 1. mcs ReferenceSources/SR.cs -t:library -out:existing.dll
// 2. mcs {https://raw.githubusercontent.com/mono/mono/wip-serialization-halfway/mcs/class/System.Runtime.Serialization/ReferenceSource/SR.cs} -t:library -out:full.dll
// 3. csharp -e "System.IO.File.WriteAllLines ("existing.txt", System.Reflection.Assembly.ReflectionOnlyLoadFrom ("existing.dll").GetTypes ().SelectMany (t => t.GetFields ()).Select (f => f.Name).ToArray ())"
// 4. csharp -e "System.IO.File.WriteAllLines ("full.txt", System.Reflection.Assembly.ReflectionOnlyLoadFrom ("full.dll").GetTypes ().SelectMany (t => t.GetFields ()).Select (f => f.Name).ToArray ())"
// 5. csharp
//	var existing = System.IO.File.ReadAllLines ("existing.txt");
//	var full = System.IO.File.ReadAllLines ("full.txt");
//  var missing = full.Where (f => !existing.Contains (f));
//  System.IO.File.WriteAllLines ("missing.cs", missing.Select (m => "public const string " + m + " = @\"" + m + "\";").ToArray ())
// 6. copy missing.cs contents here.
//

public const string AbstractElementNotSupported = @"Abstract element '{0}' is not supported.";
public const string AbstractTypeNotSupported = "The type cannot have 'abstract' set to 'true'.";
public const string AmbiguousReferencedCollectionTypes1 = "List of referenced collection types contains more than one type with same data contract name. Include only one of the following types. Only matching types can be valid references: {0}";
public const string AmbiguousReferencedCollectionTypes3 = "List of referenced collection types contains more than one type with data contract name '{0}' in namespace '{1}'. Include only one of the following types. Only matching types can be valid references: {2}";
public const string AmbiguousReferencedTypes1 = "List of referenced types contains more than one type with same data contract name. Need to exclude all but one of the following types. Only matching types can be valid references: {0}";
public const string AmbiguousReferencedTypes3 = "List of referenced types contains more than one type with data contract name '{0}' in namespace '{1}'. Need to exclude all but one of the following types. Only matching types can be valid references: {2}";
public const string AnnotationAttributeNotFound = "Invalid '{0}' annotation in type '{1}' from namespace '{2}'. Attribute '{3}' not present.";
public const string AnonymousTypeNotSupported = "Anonymous type in element '{0}' from namespace '{1}' is not supported.";
public const string AnyAttributeNotSupported = "'anyAttribute' is not supported.";
public const string ArrayItemFormMustBe = "Form for element '{0}' must be qualified.";
public const string ArraySizeAttributeIncorrect = "Array Size '{0}' is not equal to the number of elements found '{1}'.";

public const string ArrayTypeCannotBeImported = "Array type '{0}' in namespace '{1}' cannot be imported. {2}";
public const string AssemblyNotFound = "Assembly '{0}' is not found.";
public const string AttributeNotFound = "XML '{2}' '{3}:{4}' does not contain expected attribute '{0}:{1}'. The deserializer has no knowledge of which type to deserialize. Check that the type being serialized has the same contract as the type being deserialized.";
public const string BaseTypeNotISerializable = "One of its base types, '{0}' from namespace '{1}' is not ISerializable.";
public const string CannotComputeUniqueName = "A unique name cannot be computed for '{0}' because there are already Int32.MaxValue types of with the same name.";
public const string CannotDeriveFromSealedReferenceType = "Type with data contract name '{0}' in namespace '{1}' cannot be imported. Cannot derive from sealed referenced type '{2}'. ";
public const string CannotDeserializeForwardedType = "NetDataContractSerializer cannot deserialize type '{0}' because it has been type forwarded from an assembly with a lesser permission set and there is no [TypeForwardedFrom] attribute indicating the origin of the type.";
public const string CannotExportNullAssembly = @"Cannot export null assembly.";
public const string CannotExportNullKnownType = "Cannot export null type provided via KnownTypesCollection.";
public const string CannotExportNullType = @"Cannot export null type.";
public const string CannotHaveDuplicateAttributeNames = "The type contains two attributes with the same name '{0}'. Multiple attributes with the same name in one type are not supported.";
public const string CannotHaveDuplicateElementNames = "The type contains two elements with the same name '{0}'. Multiple elements with the same name in one type are not supported because members marked with DataMemberAttribute attribute must have unique names.";
public const string CannotImportInvalidSchemas = "Cannot import invalid schemas. Compilation on the XmlSchemaSet failed.";
public const string CannotImportNullDataContractName = "Cannot import type for null XmlQualifiedName specified via parameter.";
public const string CannotImportNullSchema = "Cannot import null XmlSchema contained in XmlSchemaSet specified via parameter.";
public const string CannotSetMembersForReferencedType = "Existing type '{0}' specified via the referenced types collection has been referenced in the generated code. Members cannot be added for this type since it cannot be modified.";
public const string CannotSetNamespaceForReferencedType = "Existing type '{0}' specified via the referenced types collection has been referenced in the generated code. Cannot set namespace for this type since it cannot be modified.";
public const string CannotUseGenericTypeAsBase = "Collection type cannot be generated for type '{0}' from namespace '{1}'. Cannot use a generic list type as a base type because the language does not support generic type references.";
public const string ChangingFullTypeNameNotSupported = "DataContractJsonSerializer does not support the setting of the FullTypeName of the object to be serialized to a value other than the default FullTypeName. Attempted to serialize object with full type name '{0}' and default full type name '{1}'.";
public const string CircularTypeReference = "It contains a circular reference for type '{0}' from namespace '{1}'.";
public const string ClassDataContractReturnedForGetOnlyCollection = "The use of type '{0}' as a get-only collection is not supported with NetDataContractSerializer.  Consider marking the type with the CollectionDataContractAttribute attribute or the SerializableAttribute attribute or adding a setter to the property.";
public const string CLRNamespaceMappedMultipleTimes = "CLR namespace '{2}' has already been mapped to data contract namespace '{0}'. It cannot be mapped to another data contract namespace '{1}'.";
public const string ClrTypeNotFound = "The deserializer cannot load the type to deserialize because type '{1}' could not be found in assembly '{0}'. Check that the type being serialized has the same contract as the type being deserialized and the same assembly is used.";
public const string CollectionAssignedToIncompatibleInterface = "'{0}' is a collection type and cannot be serialized when assigned to an interface type that does not implement IEnumerable ('{1}'.)";
public const string ComplexTypeRestrictionNotSupported = "Complex types derived by restriction not supported. ";
public const string ConfigDataContractSerializerSectionLoadError = "DataContractSerializer config section under System.Runtime.Serialization section group could not be loaded. Verify that machine.config is correctly set up.";
public const string ConfigIndexOutOfRange = "Configuration for known types (in the system.runtime.serialization section group, dataContractSerializer section) contains an index value '{0}' that is out of range.";
public const string ConfigMustOnlyAddParamsWithType = "Configuration for known types (in the system.runtime.serialization section group, dataContractSerializer section) contains an invalid 'parameter' element. You can only add to its parameters collection when the 'type' property is set."; // huh? the code doesn't make a lot of sense to me...
public const string ConfigMustOnlySetTypeOrIndex = "Configuration for known types (in the system.runtime.serialization section group, dataContractSerializer section) contains a 'parameter' element that has both 'index' and 'type' set. You can only set one of these values.";
public const string ConfigMustSetTypeOrIndex = "Configuration for known types (in the system.runtime.serialization section group, dataContractSerializer section) contains a 'parameter' element that has neither 'index' nor 'type' set. You must set one of these values.";
public const string CouldNotReadSerializationSchema = "An internal error has occurred. Could not load serialization schema. Consider providing schema with namespace '{0}'.";
public const string DefaultOnElementNotSupported = "Default value on element '{0}' is not supported.";
public const string DerivedTypeNotISerializable = "It is not ISerializable but its base type '{0}' in namespace '{1}' is ISerializable.";
public const string DupContractInDataContractSet = "DataContract with name '{0}' and namespace '{1}' cannot be added to DataContractSet since another contract with the same data contract name is already present and the contracts are not equivalent.";
public const string DuplicateExtensionDataSetMethod = "Invalid IExtensibleDataObject. Both '{0}' and '{1}' in type '{2}' provide property setter.";
public const string DupTypeContractInDataContractSet = @"Duplicate type contract in data contract set. Type name '{0}', for data contract '{1}' in '{2}' namespace.";
public const string ElementMaxOccursMustBe = "'maxOccurs' on element '{0}' must be 1.";
public const string ElementMinOccursMustBe = "'minOccurs' on element '{0}' must be 0 or 1.";
public const string ElementRefOnLocalElementNotSupported = "Ref to element '{0}' in '{1}' namespace is not supported.";
public const string EnumEnumerationFacetsMustHaveValue = "Enumeration facets without 'value' are not supported.";
public const string EnumListInAnonymousTypeNotSupported = "Anonymous type with <list> cannot be used to create Flags enumeration because it is not a valid enum type.";
public const string EnumListMustContainAnonymousType = "Simple type list must contain an anonymous type specifying enumeration facets.";
public const string EnumOnlyEnumerationFacetsSupported = "Facets other than enumeration facets are not supported.";
public const string EnumRestrictionInvalid = "Anonymous type with <restriction> cannot be used to create Flags enumeration because it is not a valid enum type.";
public const string EnumTypeCannotBeImported = "Enum type '{0}' in namespace '{1}' cannot be imported. {2}";
public const string EnumTypeNotSupportedByDataContractJsonSerializer = "DataContractJsonSerializer does not support data members of type '{0}'.  Consider using int, System.Object, or a concrete enum definition instead.";
public const string EnumUnionInAnonymousTypeNotSupported = "Anonymous type with <union>. cannot be used to create Flags enumeration because it is not a valid enum type.";
public const string ExtensionDataSetMustReturnVoid = "IExtensibleDataObject property setter '{1}' in type '{0}' must return void.";
public const string ExtensionDataSetParameterInvalid = "IExtensibleDataObject property setter '{1}' in type '{0}' must have a single parameter of type '{2}'.";
public const string FactoryObjectContainsSelfReference = @"Factory object contains a reference to self. Old object is '{0}', new object is '{1}'.";
public const string FactoryTypeNotISerializable = "Factory type '{0}' for ISerializable type '{1}' must also be ISerializable.";
public const string FixedOnElementNotSupported = "Fixed value on element '{0}' is not supported.";
public const string FlushBufferAlreadyInUse = "Cannot write to a buffer which is currently being flushed.";
public const string FormMustBeQualified = "Form on element '{0}' must be qualified.";
public const string GenericAnnotationAttributeNotFound = "Annotation for generic type '{0}' did not have attribute '{1}'.";
public const string GenericAnnotationForNestedLevelMustBeIncreasing = "Nested level on annotation elements '{0}' from namespace '{1}' for generic type '{2}' must be in increasing order.";
public const string GenericAnnotationHasInvalidAttributeValue = "Annotation element '{0}' from namespace '{1}' for generic type '{2}' has an invalid value '{3}' for attribute '{4}'. Expecting value to be of type '{5}'."; // dunno if this makes sense...
public const string GenericAnnotationHasInvalidElement = "Annotation for generic type '{2}' has an invalid element '{0}' from namespace '{1}'.";
public const string GenericTypeNameMismatch = "DataContract name '{0}' from namespace '{1}' does not match the generic name '{2}' from namespace '{3}'.";
public const string GenericTypeNotExportable = "Type '{0}' cannot be exported as a schema type because it is an open generic type. You can only export a generic type if all its generic parameter types are actual types.";
public const string GetOnlyCollectionMustHaveAddMethod = "Collection interface type '{0}' is being used as a get-only property and does not have an Add method. Consider adding a setter to the property or using a collection data contract that does have an Add method - for example IList or ICollection<T>.";
public const string GetRealObjectReturnedNull = "An object of type '{0}' which implements IObjectReference returned null from its GetRealObject method. Change the GetRealObject implementation to return a non-null value. ";
public const string InvalidAnnotationExpectingText = "Annotation '{0}' from namespace '{1}' has an invalid element '{2}' from namespace '{3}'. Expecting text.";
public const string InvalidAssemblyFormat = "'{0}' is an invalid value for AssemblyFormat. Only FormatterAssemblyStyle.Full or FormatterAssemblyStyle.Simple are supported.";
public const string InvalidCharacterEncountered = "Encountered invalid character '{0}'.";
public const string InvalidClassDerivation = @"Invalid class derivation from '{0}' in '{1}' namespace.";
public const string InvalidClrNameGeneratedForISerializable = @"Invalid CLR name '{2}' is generated for ISerializable type '{0}' in '{1}' namespace.";
public const string InvalidClrNamespaceGeneratedForISerializable = "ISerializable type with data contract name '{0}' in namespace '{1}' cannot be imported. The data contract namespace cannot be customized for ISerializable types and the generated namespace '{3}' does not match the required CLR namespace '{2}'. Check if the required namespace has been mapped to a different data contract namespace and consider mapping it explicitly using the namespaces collection. ";
public const string InvalidDataNode = "'{0}' is an invalid data node when deserializing extension data.";
public const string InvalidEmitDefaultAnnotation = "Annotation for element {0} in type {1} from namespace {2} specifies EmitDefaultValue as 'true'. This requires the element to be either nillable or the element's type must be a value type.";
public const string InvalidEnumBaseType = "Type '{0}' in namespace '{1}' is not a valid base type for enum '{2}' in namespace '{3}'.";
public const string InvalidISerializableDerivation = "Cannot import type '{0}' in namespace '{1}' as its base type because derived type is ISerializable but the base type is not ISerializable.";
public const string InvalidKeyValueType = "It is an invalid dictionary type. Element '{0}' must reference a complex type containing a sequence with two required elements. Either fix the schema or remove the IsDictionary annotation.";
public const string InvalidKeyValueTypeNamespace = "It is an invalid dictionary type since element '{0}' references a type from a different namespace '{1}'. Either fix the schema or remove the IsDictionary annotation.";
public const string InvalidReturnSchemaOnGetSchemaMethod = "Method '{0}.GetSchema()' must return a schema with a valid Id.";
public const string InvalidStateInExtensionDataReader = "An internal error has occurred. ExtensionDataReader is in an invalid state.";
public const string InvalidXmlDeserializingExtensionData = "The XML encountered when deserializing extension data is invalid.";
public const string IsAnyNotSupportedByNetDataContractSerializer = "Root type '{0}' is not supported at the top level by NetDataContractSerializer since it is IXmlSerializable with IsAny=true and must write all its contents including the root element.";
public const string IsDictionaryFormattedIncorrectly = "'{0}' is an invalid value for IsDictionary annotation. {1}";
public const string ISerializableAssemblyNameSetToZero = "Type '{0}' has set its ISerializable assembly name to \"0\". \"0\" is an invalid assembly name. Consider using the full name of mscorlib if you would like your type to be deserialized in that assembly.";
public const string ISerializableCannotHaveDataContract = "Type '{0}' cannot be ISerializable and have DataContractAttribute attribute.";
public const string ISerializableContainsMoreThanOneItems = "Its root sequence contains more than one particle.";
public const string ISerializableDerivedContainsOneOrMoreItems = "Derived ISerializable types cannot contain any particles.";
public const string ISerializableDoesNotContainAny = "It does not contain root sequence with a wildcard element <any>.";
public const string ISerializableMustRefFactoryTypeAttribute = @"ISerializable must have ref attribute that points to its factory type.";
public const string ISerializableTypeCannotBeImported = "ISerializable type '{0}' in namespace '{1}' cannot be imported. '{2}'";
public const string ISerializableWildcardMaxOccursMustBe = "'maxOccurs' on the wildcard element must be '{0}'.";
public const string ISerializableWildcardMinOccursMustBe = "'minOccurs' on the wildcard element must be '{0}'.";
public const string ISerializableWildcardNamespaceInvalid = "Namespace on the wildcard element must be '{0}'.";
public const string ISerializableWildcardProcessContentsInvalid = "ProcessContents on the wildcard element must be '{0}'.";
public const string IsReferenceGetOnlyCollectionsNotSupported = "Object with reference id '{0}' cannot be assigned to the collection property of type '{1}' since the property is get-only.  Consider adding a setter to the property or ensure that the get-only collection property does not reference another object.";
public const string IsValueTypeFormattedIncorrectly = "'{0}' is an invalid value for IsValueType annotation. {1}";
public const string JsonAttributeAlreadyWritten = "Cannot write attribute with local name '{0}' multiple times.";
public const string JsonAttributeMustHaveElement = "WriteStartElement must be called at least once before WriteStartAttribute may be called.";
public const string JsonCannotWriteStandaloneTextAfterQuotedText = "Cannot write a CLR value that maps to number, array, object, true, false or null in JSON after a string value has been written.";
public const string JsonCannotWriteTextAfterNonTextAttribute = "Attempted to write text after writing attribute type='{0}'. Text may be written only after the attributes type='number', type='boolean', or type='string'.";
public const string JsonDateTimeOutOfRange = "DateTime values that are greater than DateTime.MaxValue or smaller than DateTime.MinValue when converted to UTC cannot be serialized to JSON.";
public const string JsonDuplicateMemberInInput = @"The data contract type '{0}' cannot be deserialized because the data member '{1}' was found more than once in the input.";
public const string JsonDuplicateMemberNames = "The data contract type '{0}' is not serializable with DataContractJsonSerializer because the data member '{1}' is duplicated in its type hierarchy.";
public const string JsonEncodingNotSupported = "Encoding not supported in JSON. UTF-8, Unicode, and BigEndianUnicode are the only supported encodings.";
public const string JsonEncounteredUnexpectedCharacter = "Encountered unexpected character '{0}'.";
public const string JsonEndElementNoOpenNodes = "No corresponding start element is open.";
public const string JsonExpectedEncoding = "The expected encoding '{0}' does not match the actual encoding '{1}'.";
public const string JsonInvalidBytes = "Invalid byte encoding.";
public const string JsonInvalidDataTypeSpecifiedForServerType = @"The specified data type is invalid for server type. Type: '{0}', specified data type: '{1}', server type: '{2}', object '{3}'."; // I wonder if this makes sense...
public const string JsonInvalidDateTimeString = "DateTime content '{0}' does not start with '{1}' and end with '{2}' as required for JSON.";
public const string JsonInvalidFFFE = "Characters with hexadecimal values 0xFFFE and 0xFFFF are not valid.";
public const string JsonInvalidItemNameForArrayElement = "Encountered unexpected element local name '{0}' for item in collection. '{1}' is the only valid local name for elements in a collection.";
public const string JsonInvalidLocalNameEmpty = "The empty string is not a valid local name in JSON.";
public const string JsonInvalidMethodBetweenStartEndAttribute = "Cannot write content while an attribute is being written.";
public const string JsonInvalidRootElementName = "Encountered invalid root element name '{0}'. '{1}' is the only allowed root element name.";
public const string JsonInvalidStartElementCall = "WriteStartElement can be called at only the start of a document or immediately after calling WriteEndElement.";
public const string JsonInvalidWriteState = "'{0}' cannot be called while WriteState is '{1}'.";
public const string JsonMethodNotSupported = "This XmlDictionaryWriter implementation does not support the '{0}' method.";
public const string JsonMultipleRootElementsNotAllowedOnWriter = "This XmlDictionaryWriter implementation does not support the writing of multiple root elements.";
public const string JsonMustSpecifyDataType = "You must write an attribute '{0}'='{1}' after writing the attribute with local name '{2}'.";
public const string JsonMustUseWriteStringForWritingAttributeValues = "To write attribute values with this XmlDictionaryWriter implementation, you must write either string or char[] values.";
public const string JsonNamespaceMustBeEmpty = "Encountered unexpected namespace '{0}'. The namespace must be empty.";
public const string JsonNestedArraysNotSupported = @"Nested array is not supported in JSON: '{0}'";
public const string JsonNodeTypeArrayOrObjectNotSpecified = "WriteStartElement cannot be called immediately after WriteStartElement without writing the 'type'='array' or 'type='object' attribute.";
public const string JsonNoMatchingStartAttribute = "There is no open attribute.";
public const string JsonOffsetExceedsBufferSize = "The specified offset exceeds the buffer size ({0} bytes).";
public const string JsonOneRequiredMemberNotFound = "The data contract type '{0}' cannot be deserialized because the required data member '{1}' was not found.";
public const string JsonOnlyWhitespace = "Unexpected character '{0}'. '{1}' can write only white space characters.";
public const string JsonOpenAttributeMustBeClosedFirst = "Cannot call {0} while an attribute is being written.";
public const string JsonPrefixMustBeNullOrEmpty = "Encountered unexpected prefix '{0}'. The prefix must be null or empty.";
public const string JsonRequiredMembersNotFound = "The data contract type '{0}' cannot be deserialized because the required data members '{1}' were not found.";
public const string JsonServerTypeSpecifiedForInvalidDataType = @"Server type is specified for invalid data type in JSON. Server type: '{0}', type: '{1}', dataType: '{2}', object: '{3}'.";
public const string JsonSizeExceedsRemainingBufferSpace = "The specified size exceeds the remaining buffer space ('{0}' bytes).";
public const string JsonTypeNotSupportedByDataContractJsonSerializer = "DataContractJsonSerializer does not support objects of type '{0}'.";
public const string JsonUnexpectedAttributeLocalName = "Encountered unexpected attribute local name '{0}'. 'type' and '__type' are the only allowed local names for attributes. 'type' can be used to influence how data is written; its valid values are 'object', 'string', 'number', 'null', 'boolean', and 'array'. '__type' can be used to provide type hint information to the writer.";
public const string JsonUnexpectedAttributeValue = "The attribute 'type' must have one of the following strings as its values: 'string', 'number', 'array', 'object', 'null', or 'boolean'.  Encountered unexpected value '{0}'";
public const string JsonUnexpectedEndOfFile = "Unexpected end of file.";
public const string JsonUnsupportedForIsReference = "The type '{0}' cannot be serialized to JSON because its IsReference setting is '{1}'. The JSON format does not support references because there is no standardized format for representing references. To enable serialization, disable the IsReference setting on the type or an appropriate parent class of the type.";
public const string JsonWriteArrayNotSupported = "To write JSON arrays, use XML writer methods to write the attribute type=\"array\" followed by methods like WriteStartElement (with the local name \"item\"), WriteAttributeString, and WriteEndElement to write the JSON array items.";
public const string JsonWriterClosed = "The writer is closed.";
public const string JsonXmlInvalidDeclaration = "XML declaration can only be written at the beginning of the document.";
public const string JsonXmlProcessingInstructionNotSupported = "Processing instructions (other than the XML declaration) are not supported.";
public const string KeyTypeCannotBeParsedInSimpleDictionary = "The dictionary of type '{0}' cannot be deserialized as a simple dictionary because its key type '{1}' does not have a public static Parse method.";
public const string KnownTypeConfigGenericParamMismatch = "The type '{0}' in config has '{1}' generic parameter(s) but '{2}' generic argument(s) were provided. The number of generic arguments must match the number of generic parameters.";
public const string KnownTypeConfigIndexOutOfBounds = @"For known type configuration, index is out of bound. Root type: '{0}' has {1} type arguments, and index was {2}.";
public const string KnownTypeConfigIndexOutOfBoundsZero = "The type '{0}' in config has '{1}' generic parameters(s). Parameter '{2}' cannot be accessed.";
public const string KnownTypeConfigObject = "The type System.Object cannot be used as a declared type in config.";
public const string MaxMimePartsExceeded = "The number of MIME parts in the MTOM message exceeded the current quota '{0}'. To increase the quota, change the '{1}' setting in the AppSettings section of the configuration file.";
public const string MimeContentTypeHeaderInvalid = "Invalid MIME content-type header encountered on read.";
public const string MimeHeaderInvalidCharacter = "Character '{0}' (hexadecimal value 0x{1}) not valid in MIME header.";
public const string MimeMessageGetContentStreamCalledAlready = "Content stream can be retrieved from MIME message only once.";
public const string MimeReaderHeaderAlreadyExists = "'{0}' MIME header is specified multiple times.";
public const string MimeReaderMalformedHeader = "Malformed header.";
public const string MimeReaderResetCalledBeforeEOF = "Reset called on MIME header reader before end of file.";
public const string MimeReaderTruncated = "Unexpected end of file.";
public const string MimeVersionHeaderInvalid = "Invalid mime-version header encountered on read.";
public const string MimeWriterInvalidStateForClose = @"MIME writer is at invalid state for closing.";
public const string MimeWriterInvalidStateForContent = @"MIME writer is at invalid state for content.";
public const string MimeWriterInvalidStateForHeader = @"MIME writer is at invalid state for header.";
public const string MimeWriterInvalidStateForStartPart = @"MIME writer is at invalid state for starting a part.";
public const string MimeWriterInvalidStateForStartPreface = @"MIME writer is at invalid state for starting preface.";
public const string MissingSchemaType = "Schema type '{0}' returned by CLR type '{1}' is not found in the XmlSchemaSet.";
public const string MixedContentNotSupported = "Complex type with mixed content is not supported.";
public const string MtomBoundaryInvalid = "'{0}' not a valid MIME boundary.";
public const string MtomBufferQuotaExceeded = "The maximum buffer size ({0}) has been exceeded while reading MTOM data. This quota may be increased by changing the maxBufferSize setting used when creating the MTOM reader.";
public const string MtomContentTransferEncodingNotPresent = "Content-Transfer-Encoding header with value '{0}' must be present for binary part.";
public const string MtomContentTransferEncodingNotSupported = "'{0}' Content-Transfer-Encoding not supported for infoset. Must be one of '{1}', '{2}', or '{3}'.";
public const string MtomContentTypeInvalid = "contentType must be non-zero length string.";
public const string MtomDataMustNotContainXopInclude = "XML data contained in MTOM messages must not contain element with name '{0}' from namespace '{1}'.";
public const string MtomExceededMaxSizeInBytes = "The 'maximum size in bytes' quota ({0}) has been exceeded while writing MTOM data. This quota may be increased by changing the maxSizeInBytes setting used when creating the MTOM writer.";
public const string MtomInvalidCIDUri = "Invalid URI '{0}' specified for MIME part Content-ID is not conformant cid URI.";
public const string MtomInvalidEmptyURI = "URI specified for MIME part Content-ID cannot be empty.";
public const string MtomInvalidStartUri = "Invalid start URI for infoset '{0}'.";
public const string MtomInvalidTransferEncodingForMimePart = "Content-Transfer-Encoding '{0}' not supported for binary part. Must be '{1}'.";
public const string MtomMessageContentTypeNotFound = "Content-Type header for MTOM message not found. ";
public const string MtomMessageInvalidContent = "MTOM message not valid. Does not contain correctly formatted content following headers.";
public const string MtomMessageInvalidContentInMimePart = "MTOM message not valid. One or more MIME parts in the message does not contain correctly formatted content and/or boundary string.";
public const string MtomMessageInvalidMimeVersion = "'{0}' not a valid MIME version. MTOM messages must have MIME version '{1}'.";
public const string MtomMessageNotApplicationXopXml = "MTOM messages must have type '{0}'.";
public const string MtomMessageNotMultipart = "MTOM messages must have media type '{0}' and media subtype '{1}'.";
public const string MtomMessageRequiredParamNotSpecified = "MTOM messages must have non-zero length '{0}' parameter in Content-Type header.";
public const string MtomMimePartReferencedMoreThanOnce = "MTOM message not valid. Infoset references MIME part with Content-ID '{0}' more than once.";
public const string MtomPartNotFound = "MIME part with Content-ID '{0}' not found.";
public const string MtomRootContentTypeNotFound = "Content-Type header for root MIME part not found.";
public const string MtomRootNotApplicationXopXml = "Root MIME part must have media type '{0}' and media subtype '{1}'.";
public const string MtomRootPartNotFound = "Root MIME part containing infoset not found.";
public const string MtomRootRequiredParamNotSpecified = "Root MIME part must contain non-zero length value for '{0}' parameter in Content-Type header.";
public const string MtomRootUnexpectedCharset = "Unexpected charset '{0}' found in root MIME part. Expecting '{1}'.";
public const string MtomRootUnexpectedType = "Unexpected type '{0}' found in root MIME part. Message header specifies '{1}'.";
public const string MtomXopIncludeHrefNotSpecified = "Mandatory attribute '{0}' not found on XOP Include element.";
public const string MtomXopIncludeInvalidXopAttributes = "XOP Include element has invalid attribute '{0}' from XOP namespace '{1}'.";
public const string MtomXopIncludeInvalidXopElement = "XOP Include element has invalid child element '{0}' from XOP namespace '{1}'.";
public const string MustContainOnlyLocalElements = "The root sequence must contain only local elements. Group ref, choice, any and nested sequences are not supported.";
public const string NoAsyncWritePending = "There is no pending asynchronous write on this stream. Ensure that there is pending write on the stream or verify that the implementation does not try to complete the same operation multiple times.";
public const string NonOptionalFieldMemberOnIsReferenceSerializableType = @"For type '{0}', non-optional field member '{1}' is on the Serializable type that has IsReference as {2}.";
public const string OnlyDataContractTypesCanHaveExtensionData = "Type '{0}' does not have DataContractAttribute attribute and therefore cannot support IExtensibleDataObject. ";
public const string PartialTrustISerializableNoPublicConstructor = "The ISerializable type '{0}' cannot be deserialized in partial trust because it does not have a public constructor with parameters (SerializationInfo, StreamingContext).";
public const string QueryGeneratorPathToMemberNotFound = "Cannot find a path to the member when generating the XPath query.";
public const string ReadNotSupportedOnStream = @"Read operation is not supported on the Stream.";
public const string ReadOnlyClassDeserialization = "{0} The class cannot be deserialized.";
public const string ReadOnlyCollectionDeserialization = "Collection type '{0}' cannot be deserialized since it";
public const string RecursiveCollectionType = @"Type '{0}' involves recursive collection.";
public const string RedefineNotSupported = "Redefine is not supported.";
public const string ReferencedBaseTypeDoesNotExist = "Collection type cannot be generated for type '{0}' from namespace '{1}'. Rename the type to '{2}' in namespace '{3}' or reference an existing collection type that implements '{4}' or '{5}' which can be used as a base type for the generated collection."; // is it the expected message? I'm quite unsure.
public const string ReferencedCollectionTypesCannotContainNull = "ReferencedCollectionTypes specified via ImportOptions must contain valid types. Cannot contain null.";
public const string ReferencedTypeDoesNotMatch = "Referenced type '{0}' with data contract name '{1}' in namespace '{2}' cannot be used since it does not match imported DataContract. Need to exclude this type from referenced types.";
public const string ReferencedTypeMatchingMessage = "(matching)";
public const string ReferencedTypeNotMatchingMessage = "(not matching)";
public const string ReferencedTypesCannotContainNull = "ReferencedTypes specified via ImportOptions must contain valid types. Cannot contain null.";
public const string RequiresClassDataContractToSetIsISerializable = "Only classes can be generated as ISerializable. ";
public const string RootParticleMustBeSequence = "The root particle must be a sequence.";
public const string RootSequenceMaxOccursMustBe = "'maxOccurs' on the root sequence must be 1.";
public const string RootSequenceMustBeRequired = "'minOccurs' on the root sequence must be 1.";
public const string SeekNotSupportedOnStream = @"Seek operation is not supported on this Stream.";
public const string SerializationInfo_ConstructorNotFound = "The constructor with parameters (SerializationInfo, StreamingContext) is not found in ISerializable type '{0}'.";
public const string SimpleContentNotSupported = "Complex types with simple content extension are not supported.";
public const string SimpleTypeRestrictionDoesNotSpecifyBase = "Simple type restriction must specify a base type.";
public const string SimpleTypeUnionNotSupported = "Simple types with <union> content are not supported.";
public const string SpecifiedTypeNotFoundInSchema = "Invalid type specified. Type with name '{0}' not found in schema with namespace '{1}'.";
public const string SubstitutionGroupOnElementNotSupported = @"substitutionGroups on elements are not supported.";
public const string SurrogatesWithGetOnlyCollectionsNotSupported = "Using surrogates with get-only collection properties is not supported.  Consider removing the surrogate associated with '{0}' or adding a setter to '{1}.{2}'. ";
public const string SurrogatesWithGetOnlyCollectionsNotSupportedSerDeser = "Using surrogates with get-only collection properties is not supported.  Consider removing the surrogate associated with '{0}'. ";
public const string TopLevelElementRepresentsDifferentType = "The global element found in the schema with same name references a different type '{0}' in namespace '{1}'. Data contract types must have the same name as their root element name. Consider removing the global element or changing its type.";
public const string TraceCodeElementIgnored = "An unrecognized element was encountered in the XML during deserialization which was ignored.";
public const string TraceCodeFactoryTypeNotFound = "The deserializer has no knowledge of the type to use during deserialization. Consider adding the type specified as factory type in the XML to the list of known types - for example by using the KnownTypeAttribute attribute.";
public const string TraceCodeObjectWithLargeDepth = "Writing an object with a recursive structure has limitations when it has large depth. Consider reducing the depth of the object.";
public const string TraceCodeReadObjectBegin = "Starting ReadObject";
public const string TraceCodeReadObjectEnd = "Finished ReadObject";
public const string TraceCodeWriteObjectBegin = "Starting WriteObject";
public const string TraceCodeWriteObjectContentBegin = "Starting WriteObjectContent";
public const string TraceCodeWriteObjectContentEnd = "Finished WriteObjectContent";
public const string TraceCodeWriteObjectEnd = "Finished WriteObject";
public const string TraceCodeXsdExportAnnotationFailed = "Failed to export annotation during XSD export.";
public const string TraceCodeXsdExportBegin = "Starting schema export";
public const string TraceCodeXsdExportDupItems = "Encountered duplicate items when generating schemas during XSD export.";
public const string TraceCodeXsdExportEnd = "Finished schema export";
public const string TraceCodeXsdExportError = "Error on schema export";
public const string TraceCodeXsdImportAnnotationFailed = "Failed to import annotation during XSD import.";
public const string TraceCodeXsdImportBegin = "Starting schema import";
public const string TraceCodeXsdImportEnd = "Finished schema import";
public const string TraceCodeXsdImportError = "Error on schema import";
public const string TypeCannotBeForwardedFrom = @"Type '{0}' in assembly '{1}' cannot be forwarded from assembly '{2}'.";
public const string TypeCannotBeImported = "Type '{0}' in namespace '{1}' cannot be imported. {2}";
public const string TypeCannotBeImportedHowToFix = "{0} Either change the schema so that the types can map to data contract types or use ImportXmlType or use a different serializer."; // I cannot see where HowToFix is given from...
public const string TypeHasNotBeenImported = "Type '{0}' from namespace '{1}' has not been imported from schema. Consider first importing this type by calling one of the Import methods on XsdDataContractImporter.";
public const string TypeMustBeIXmlSerializable = @"Type '{0}' must be IXmlSerializable. Contract type: '{1}', contract name: '{2}' in '{3}' namespace.";
public const string TypeShouldNotContainAttributes = "Attributes must be optional and from namespace '{0}'.";
public const string UnknownXmlType = "Type '{0}' is not a valid XML type.";
public const string WriteBufferOverflow = "An internal error has occurred. Overflow on MIME writer buffer.";
public const string WriteNotSupportedOnStream = "Write not supported on stream '{0}'.";
public const string XmlCanonicalizationNotStarted = "Canonicalization not started.";
public const string XmlCanonicalizationStarted = "Canonicalization already started.";
public const string XmlMaxArrayLengthOrMaxItemsQuotaExceeded = "The maximum array length quota ({0}) or the maximum items in object graph quota has been exceeded while reading XML data. These quotas may be increased by changing the MaxArrayLength property on XmlDictionaryReaderQuotas or the MaxItemsInObjectGraph setting.";
public const string XmlMaxBytesPerReadExceeded = "The 'maximum bytes per Read operation' quota ({0}) has been exceeded while reading XML data. Long element start tags (consisting of the element name, attribute names and attribute values) may trigger this quota. This quota may be increased by changing the MaxBytesPerRead property on the XmlDictionaryReaderQuotas object used when creating the XML reader.";
public const string XmlMaxDepthExceeded = "The maximum read depth ({0}) has been exceeded because XML data being read has more levels of nesting than is allowed by the quota. This quota may be increased by changing the MaxDepth property on the XmlDictionaryReaderQuotas object used when creating the XML reader.";
public const string XmlMaxStringContentLengthExceeded = "The maximum string content length quota ({0}) has been exceeded while reading XML data. This quota may be increased by changing the MaxStringContentLength property on the XmlDictionaryReaderQuotas object used when creating the XML reader.";
public const string XmlObjectAssignedToIncompatibleInterface = "'{0}' is an XML type and cannot be serialized when assigned to an interface type that does not implement IXmlSerializable ('{1}'.)";

#endregion

	// CoreFX
	public const string PlatformNotSupported_SchemaImporter = "The implementation of the function requires System.Runtime.Serialization.SchemaImporter which is not supported on this platform.";
	public const string PlatformNotSupported_IDataContractSurrogate = "The implementation of the function requires System.Runtime.Serialization.IDataContractSurrogate which is not supported on this platform.";

	internal static string Format(string resourceFormats)
	{
		return resourceFormats;
	}

	internal static string Format(string resourceFormat, object p1)
	{
		return string.Format (CultureInfo.InvariantCulture, resourceFormat, p1);
	}
}
}
