# Login, signup and password recovery contract

Web uses `ApiResponse<T>`: `{ response, code, description, error }`. Requests are JSON camelCase. Auth cookies are HttpOnly and Web never stores tokens.

| Screen | Request | Success |
|---|---|---|
| Login | `POST /api/auth/login` `{userId,password,rememberMe}` | `response.status=Success` with user, or `OTPRequired` with `otpId,sentTo,expiresOn` |
| Signup | `POST /api/auth/register` company and user fields | `response.otpId,sentTo,expiresOn`; follow with signup OTP |
| Signup OTP | `POST /api/auth/verify-otp` `{otpId,otpValue,rememberMe}` | `Success`, `IncorrectOTP` or `Expired` |
| Resend signup OTP | `POST /api/auth/resend-otp` `{otpId}` | new `otpId,sentTo,expiresOn` |
| Request password reset | `POST /api/auth/forgot-password` `{email}` | generic acknowledgment for known and unknown email |
| Reset password | `POST /api/auth/reset-password` `{email,otpValue,newPassword}` | success or generic invalid/expired code error |

Recovery OTP uses existing `tb_otp_codes`, purpose `PasswordReset`, six digits, ten minutes, five attempts. Request has a 60 second cooldown and five per hour for known accounts, with a generic acknowledgment. On successful reset, OTP is consumed, password hash updated, login lockout cleared, and active refresh tokens revoked. Access JWTs can remain usable until their 15 minute expiry.

Web setup: `http://localhost:4200` calls API at `http://localhost:5100/api`; API targets database `LAB`. SQL credentials, JWT secret and SMTP must be supplied through runtime secrets. A running UI alone does not prove the database flow.

## Implementation order

1. Keep login/signup on existing API contracts and match their validators and select values in Web.
2. Add recovery endpoints with the existing OTP repository and password hasher.
3. Show recovery request and reset forms in Web; use API errors and wait for success before navigation.
4. Run API endpoint tests on SQLite and build Web. Run a live email/database smoke test after runtime SQL and SMTP configuration is available.
