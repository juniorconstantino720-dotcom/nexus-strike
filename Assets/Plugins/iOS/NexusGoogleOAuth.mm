#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <GoogleSignIn/GoogleSignIn.h>
#include <stdlib.h>
#include <string.h>

static char *NexusGoogleResult = NULL;
static BOOL NexusGoogleCancelled = NO;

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

static UIViewController *NexusGoogleFindPresentingViewController(void)
{
    UIWindow *keyWindow = nil;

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
                {
                    keyWindow = window;
                    break;
                }
            }

            if (keyWindow != nil)
                break;
        }
    }

#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
    if (keyWindow == nil)
        keyWindow = UIApplication.sharedApplication.keyWindow;
#pragma clang diagnostic pop

    UIViewController *controller = keyWindow.rootViewController;
    while (controller.presentedViewController != nil &&
           !controller.presentedViewController.isBeingDismissed)
    {
        controller = controller.presentedViewController;
    }

    return controller;
}

extern "C" void NexusGoogleOAuthStart(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        NexusGoogleCancelled = NO;
        NexusGoogleSetResult(nil);

        NSString *iosClientId = [[NSBundle mainBundle] objectForInfoDictionaryKey:@"GIDClientID"];
        NSString *serverClientId = [[NSBundle mainBundle] objectForInfoDictionaryKey:@"GIDServerClientID"];

        if (iosClientId.length == 0 || serverClientId.length == 0)
        {
            NexusGoogleSetResult(@"ERROR:Os Client IDs do Google não foram configurados no Info.plist.");
            return;
        }

        UIViewController *presentingController = NexusGoogleFindPresentingViewController();
        if (presentingController == nil)
        {
            NexusGoogleSetResult(@"ERROR:Não foi possível localizar a tela do aplicativo para abrir o Google.");
            return;
        }

        GIDConfiguration *configuration =
            [[GIDConfiguration alloc] initWithClientID:iosClientId
                                         serverClientID:serverClientId];

        GIDSignIn.sharedInstance.configuration = configuration;

        [GIDSignIn.sharedInstance
            signInWithPresentingViewController:presentingController
                                    completion:^(GIDSignInResult *signInResult, NSError *error)
        {
            if (NexusGoogleCancelled)
                return;

            if (error != nil)
            {
                NexusGoogleSetResult([NSString stringWithFormat:@"ERROR:%@",
                                      error.localizedDescription ?: @"Falha na autenticação Google."]);
                return;
            }

            NSString *idToken = signInResult.user.idToken.tokenString;
            if (idToken.length == 0)
            {
                NexusGoogleSetResult(@"ERROR:O Google não retornou um token de identidade.");
                return;
            }

            NexusGoogleSetResult(idToken);
        }];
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
        NexusGoogleCancelled = YES;
    });
}

extern "C" void NexusGoogleOAuthSignOut(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        [GIDSignIn.sharedInstance signOut];
        NexusGoogleSetResult(nil);
    });
}
