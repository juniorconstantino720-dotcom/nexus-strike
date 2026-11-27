#import <Foundation/Foundation.h>
#import <Security/Security.h>

static NSString *const NexusKeychainService = @"com.nexusstrike.game.auth";

static NSMutableDictionary *NexusKeychainQuery(NSString *account)
{
    NSMutableDictionary *query = [NSMutableDictionary dictionary];
    query[(__bridge id)kSecClass] = (__bridge id)kSecClassGenericPassword;
    query[(__bridge id)kSecAttrService] = NexusKeychainService;
    query[(__bridge id)kSecAttrAccount] = account;
    return query;
}

extern "C" void NexusKeychainSet(const char *accountUTF8, const char *valueUTF8)
{
    if (!accountUTF8 || !valueUTF8) return;
    NSString *account = [NSString stringWithUTF8String:accountUTF8];
    NSData *data = [[NSString stringWithUTF8String:valueUTF8] dataUsingEncoding:NSUTF8StringEncoding];

    NSMutableDictionary *query = NexusKeychainQuery(account);
    SecItemDelete((__bridge CFDictionaryRef)query);

    NSMutableDictionary *add = [query mutableCopy];
    add[(__bridge id)kSecValueData] = data;
    add[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
    OSStatus status = SecItemAdd((__bridge CFDictionaryRef)add, NULL);
    if (status != errSecSuccess) {
        NSLog(@"[NEXUS STRIKE] Keychain save failed with status %d", (int)status);
    }
}

extern "C" const char *NexusKeychainGet(const char *accountUTF8)
{
    if (!accountUTF8) return NULL;
    NSString *account = [NSString stringWithUTF8String:accountUTF8];
    NSMutableDictionary *query = NexusKeychainQuery(account);
    query[(__bridge id)kSecReturnData] = (__bridge id)kCFBooleanTrue;
    query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;

    CFTypeRef result = NULL;
    OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
    if (status != errSecSuccess || !result) return NULL;

    NSData *data = (__bridge_transfer NSData *)result;
    NSString *value = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
    if (!value) return NULL;
    return strdup([value UTF8String]);
}

extern "C" void NexusKeychainDelete(const char *accountUTF8)
{
    if (!accountUTF8) return;
    NSString *account = [NSString stringWithUTF8String:accountUTF8];
    NSMutableDictionary *query = NexusKeychainQuery(account);
    SecItemDelete((__bridge CFDictionaryRef)query);
}
