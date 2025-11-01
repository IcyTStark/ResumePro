#import <Foundation/Foundation.h>
#import <Security/Security.h>
#import <UIKit/UIKit.h>

static NSString * const kDeviceIdentifierKey = @"com.nukeboxstudios.deviceid";

// Concurrent queue for Keychain operations
static dispatch_queue_t keychainQueue = nil;

__attribute__((constructor))
static void initialize() {
    keychainQueue = dispatch_queue_create("com.nukeboxstudios.keychainQueue", DISPATCH_QUEUE_CONCURRENT);
}

NSString* GetDeviceIdentifierThreadSafe() {
    __block NSString *deviceId = nil;
    
    // Synchronous dispatch to ensure thread-safe retrieval
    dispatch_sync(keychainQueue, ^{
        // Check if the device ID exists in Keychain
        NSDictionary *query = @{
            (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
            (__bridge id)kSecAttrAccount: kDeviceIdentifierKey,
            (__bridge id)kSecReturnData: @YES,
            (__bridge id)kSecMatchLimit: (__bridge id)kSecMatchLimitOne
        };
        
        CFTypeRef result = NULL;
        OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
        
        if (status == errSecSuccess) {
            NSData *data = (__bridge_transfer NSData *)result;
            deviceId = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
        }
        
        // If not found, generate and store a new UUID
        if (!deviceId) {
            deviceId = [[NSUUID UUID] UUIDString];
            
            // Prepare Keychain entry
            NSDictionary *addQuery = @{
                (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
                (__bridge id)kSecAttrAccount: kDeviceIdentifierKey,
                (__bridge id)kSecValueData: [deviceId dataUsingEncoding:NSUTF8StringEncoding]
            };
            
            // First, try to delete any existing item to avoid duplicate entries
            SecItemDelete((__bridge CFDictionaryRef)@{
                (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
                (__bridge id)kSecAttrAccount: kDeviceIdentifierKey
            });
            
            // Add new item
            OSStatus addStatus = SecItemAdd((__bridge CFDictionaryRef)addQuery, NULL);
            
            if (addStatus != errSecSuccess) {
                NSLog(@"[GetDeviceIdentifier] Failed to add device ID to Keychain. Error code: %d", (int)addStatus);
            }
        }
    });
    
    return deviceId;
}

const char* GetPersistentDeviceId() {
    NSString *deviceId = GetDeviceIdentifierThreadSafe();
    
    // Robust UTF8String conversion with NULL check
    if (deviceId == nil) {
        NSLog(@"[GetPersistentDeviceId] Generated device ID is nil");
        return NULL;
    }
    
    const char *deviceIdCString = [deviceId UTF8String];
    
    // Additional NULL check
    if (deviceIdCString == NULL) {
        NSLog(@"[GetPersistentDeviceId] UTF8String conversion failed");
        return NULL;
    }
    
    // Safely allocate and copy string
    size_t length = strlen(deviceIdCString) + 1;
    char *persistentDeviceId = (char *)malloc(length);
    
    if (persistentDeviceId) {
        strcpy(persistentDeviceId, deviceIdCString);
        return persistentDeviceId;
    }
    
    NSLog(@"[GetPersistentDeviceId] Memory allocation failed");
    return NULL;
}

// Method to free allocated memory
void FreePersistentDeviceId(const char* deviceId) {
    if (deviceId) {
        free((void *)deviceId);
    }
}
