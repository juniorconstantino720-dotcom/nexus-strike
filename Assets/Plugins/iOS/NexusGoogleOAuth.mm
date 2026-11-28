#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AuthenticationServices/AuthenticationServices.h>
#include <stdlib.h>
#include <string.h>

static ASWebAuthenticationSession *NexusGoogleSession = nil;
static char *NexusGoogleResult = NULL;

static void NexusGoogleSetResult(NSString *value)
{
    if (NexusGoogleResult != NULL)
    {
        free(NexusGoogleResult);
        NexusGoogleResult = NULL;
    }

    if (value != nil)
        NexusGoogleResult = strdup([value UTF8String]);
}

@interface NexusGooglePresentationContext : NSObject <ASWebAuthenticationPresentationContextProviding>
@end

@implementation NexusGooglePresentationContext

- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession *)session API_AVAILABLE(ios(13.0))
{
    if (@available(iOS 13.0, *))
    {
        for (UIScene *scene in UIApplication.sharedApplication.connectedScenes)
        {
            if (![scene isKindOfClass:[UIWindowScene class]])
                continue;

            UIWindowScene *windowScene = (UIWindowScene *)scene;
            for (UIWindow *window in windowScene.windows)
            {
                if (window.isKeyWindow)
                    return window;
            }
        }
    }

#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
    UIWindow *fallback = UIApplication.sharedApplication.keyWindow;
#pragma clang diagnostic pop
    if (fallback != nil)
        return fallback;

    return [[UIWindow alloc] initWithFrame:UIScreen.mainScreen.bounds];
}

@end

static NexusGooglePresentationContext *NexusGoogleContext = nil;

extern "C" void NexusGoogleOAuthStart(const char *authorizationURLUTF8, const char *callbackSchemeUTF8)
{
    if (authorizationURLUTF8 == NULL || callbackSchemeUTF8 == NULL)
    {
        NexusGoogleSetResult(@"ERROR:Google OAuth configuration is incomplete.");
        return;
    }

    NSString *urlString = [NSString stringWithUTF8String:authorizationURLUTF8];
    NSString *callbackScheme = [NSString stringWithUTF8String:callbackSchemeUTF8];
    NSURL *authorizationURL = [NSURL URLWithString:urlString];

    if (authorizationURL == nil || callbackScheme.length == 0)
    {
        NexusGoogleSetResult(@"ERROR:Google OAuth URL is invalid.");
        return;
    }

    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 13.0, *))
        {
            if (NexusGoogleSession != nil)
            {
                [NexusGoogleSession cancel];
                NexusGoogleSession = nil;
            }

            NexusGoogleSetResult(nil);
            NexusGoogleContext = [[NexusGooglePresentationContext alloc] init];

            NexusGoogleSession = [[ASWebAuthenticationSession alloc]
                initWithURL:authorizationURL
                callbackURLScheme:callbackScheme
                completionHandler:^(NSURL *callbackURL, NSError *error)
            {
                if (error != nil)
                {
                    if (error.code == ASWebAuthenticationSessionErrorCodeCanceledLogin)
                        NexusGoogleSetResult(@"ERROR:Login Google cancelado.");
                    else
                        NexusGoogleSetResult([NSString stringWithFormat:@"ERROR:%@", error.localizedDescription ?: @"Falha na autenticação Google."]);
                }
                else if (callbackURL != nil)
                {
                    NexusGoogleSetResult([NSString stringWithFormat:@"URL:%@", callbackURL.absoluteString]);
                }
                else
                {
                    NexusGoogleSetResult(@"ERROR:O Google não retornou uma resposta.");
                }

                NexusGoogleSession = nil;
            }];

            NexusGoogleSession.presentationContextProvider = NexusGoogleContext;
            NexusGoogleSession.prefersEphemeralWebBrowserSession = NO;

            if (![NexusGoogleSession start])
            {
                NexusGoogleSession = nil;
                NexusGoogleSetResult(@"ERROR:Não foi possível abrir a autenticação Google.");
            }
        }
        else
        {
            NexusGoogleSetResult(@"ERROR:O login Google requer iOS 13 ou superior.");
        }
    });
}

extern "C" const char *NexusGoogleOAuthGetResult(void)
{
    return NexusGoogleResult;
}

extern "C" void NexusGoogleOAuthClearResult(void)
{
    if (NexusGoogleResult != NULL)
    {
        free(NexusGoogleResult);
        NexusGoogleResult = NULL;
    }
}

extern "C" void NexusGoogleOAuthCancel(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (NexusGoogleSession != nil)
        {
            [NexusGoogleSession cancel];
            NexusGoogleSession = nil;
        }
        NexusGoogleOAuthClearResult();
    });
}
