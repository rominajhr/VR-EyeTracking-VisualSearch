if(NOT TARGET OpenXR::openxr_loader)
add_library(OpenXR::openxr_loader SHARED IMPORTED)
set_target_properties(OpenXR::openxr_loader PROPERTIES
    IMPORTED_LOCATION "C:/Users/Asus/.gradle/caches/8.13/transforms/bda7d060f341e7146c87d3bbe87ac293/transformed/jetified-openxr_loader/prefab/modules/openxr_loader/libs/android.arm64-v8a/libopenxr_loader.so"
    INTERFACE_INCLUDE_DIRECTORIES "C:/Users/Asus/.gradle/caches/8.13/transforms/bda7d060f341e7146c87d3bbe87ac293/transformed/jetified-openxr_loader/prefab/modules/openxr_loader/include"
    INTERFACE_LINK_LIBRARIES ""
)
endif()

