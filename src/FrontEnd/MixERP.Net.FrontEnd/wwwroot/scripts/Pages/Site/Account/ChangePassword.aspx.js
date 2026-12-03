// Semantic UI client validation of the change password form.
// initializeChangePasswordForm runs on document ready (prerendered markup) and again from ChangePassword.razor once the
// interactive render has replaced the prerendered DOM; validateChangePasswordForm is the former OnClientClick
// ("return $('.form').form('validate form');": only an explicit false cancels the server click).
function initializeChangePasswordForm() {
    $('.form').form({
        currentPassword: {
            identifier: 'PasswordInputPassword',
            rules: [
                {
                    type: 'empty',
                    prompt: Resources.Warnings.PleaseEnterCurrentPassword()
                }
            ]
        },
        newPassword: {
            identifier: 'NewPasswordInputPassword',
            rules: [
                {
                    type: 'not_matches[PasswordInputPassword]',
                    prompt: Resources.Warnings.NewPasswordCannotBeOldPassword()
                },
                {
                    type: 'empty',
                    prompt: Resources.Warnings.PleaseEnterNewPassword()
                }
            ]
        },
        confirmPassword: {
            identifier: 'ConfirmPasswordInputPassword',
            rules: [
                {
                    type: 'match[NewPasswordInputPassword]',
                    prompt: Resources.Warnings.ConfirmationPasswordDoesNotMatch()
                }
            ]
        }
    }, {
        on: 'blur'
    });
};

function validateChangePasswordForm() {
    return $('.form').form('validate form') !== false;
};

$(document).ready(function() {
    initializeChangePasswordForm();
});
