package jacaunity.utils;

import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.MapperFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.json.JsonMapper;
import org.apache.commons.text.StringEscapeUtils;

/**
 * JSON conversions with Jackson, shared by artifacts and agents. Unknown properties are ignored.
 */
public class ObjectMapperUtils {

    private static final ObjectMapper objectMapper = JsonMapper.builder()
            .configure(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES, false)
            .build();

    // Used only by convertObject(sourceObject, Class). It is a separate mapper because changing the
    // configuration of the shared one would affect every later conversion.
    private static final ObjectMapper caseInsensitiveMapper = JsonMapper.builder()
            .configure(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES, false)
            .configure(MapperFeature.ACCEPT_CASE_INSENSITIVE_PROPERTIES, true)
            .build();

    // Converts an object (e.g. a Map read from JSON) into targetClass; property names are case-
    // insensitive.
    public static <T, R> R convertObject(T sourceObject, Class<R> targetClass) {
        return caseInsensitiveMapper.convertValue(sourceObject, targetClass);
    }

    // Converts an object into a generic type, e.g. new TypeReference<List<ItemInfoModel>>() {}.
    public static <T, R> R convertObject(T sourceObject, TypeReference<R> targetClass) {
        return objectMapper.convertValue(sourceObject, targetClass);
    }


    // Reads JSON into the requested type. The string is unescaped first, because the .jcm file
    // contains the properties of the artifacts as escaped JSON.
    public static <T> T convertJsonStringToObject(String jsonString, TypeReference<T> typeReference) {
        try {
            String unescapedJson = StringEscapeUtils.unescapeJava(jsonString);
            return objectMapper.readValue(unescapedJson, typeReference);
        } catch (Exception e) {
            throw new RuntimeException("Error converting JSON to object", e);
        }
    }

    // Converts an object into JSON; null if it fails.
    public static <T> String convertIntoJsonString(T object){
        try{
            return objectMapper.writeValueAsString(object);
        }catch (Exception e){
            System.out.println("Exception occurred when convert object into json string. " + e);
        }
        return null;
    }
}
