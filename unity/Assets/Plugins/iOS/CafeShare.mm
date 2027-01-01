#import <UIKit/UIKit.h>

extern "C" UIViewController* UnityGetGLViewController();

extern "C" bool _CafeShare(const void* png, int length, const char* message)
{
    UIImage* image = [UIImage imageWithData:[NSData dataWithBytes:png length:length]];
    UIViewController* root = UnityGetGLViewController();
    if (image == nil || root == nil) return false;

    NSString* text = [NSString stringWithUTF8String:message];
    UIActivityViewController* sheet =
        [[UIActivityViewController alloc] initWithActivityItems:@[ image, text ] applicationActivities:nil];
    // iPad shows the sheet as a popover and needs an anchor.
    sheet.popoverPresentationController.sourceView = root.view;
    sheet.popoverPresentationController.sourceRect =
        CGRectMake(CGRectGetMidX(root.view.bounds), CGRectGetMidY(root.view.bounds), 1, 1);
    sheet.popoverPresentationController.permittedArrowDirections = 0;
    [root presentViewController:sheet animated:YES completion:nil];
    return true;
}
