#import "TDKeychainManager.h"
#include <stdlib.h>

extern "C" {
    const char* GetKeychainItem(const char* key) {
        NSString *value = [TDKeychainManager itemForKey:[NSString stringWithUTF8String:key]];
        if (value == nil) return NULL;
        return strdup([value UTF8String]);
    }

    void FreeKeychainItem(const char* ptr) {
        free((void*)ptr);
    }

    void SetKeychainItem(const char* key, const char* value) {
        [TDKeychainManager saveItem:[NSString stringWithUTF8String:value] forKey:[NSString stringWithUTF8String:key]];
    }
}
