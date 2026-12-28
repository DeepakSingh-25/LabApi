using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.Auth
{
    // GET api/auth/captcha — naya captcha challenge
    public record GetCaptchaQuery : IRequest<ApiResponse<CaptchaResultDto>>;

    public class GetCaptchaQueryHandler(ICaptchaService captcha) : IRequestHandler<GetCaptchaQuery, ApiResponse<CaptchaResultDto>>
    {
        public Task<ApiResponse<CaptchaResultDto>> Handle(GetCaptchaQuery request, CancellationToken cancellationToken)
        {
            var challenge = captcha.Generate();
            return Task.FromResult(ApiResponse<CaptchaResultDto>.Success(
                new CaptchaResultDto(challenge.CaptchaId, challenge.ImageSvg, challenge.ExpiresOn)));
        }
    }
}
