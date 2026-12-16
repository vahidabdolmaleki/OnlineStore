namespace Shop.Domain.Exceptions;

public sealed class DuplicateCouponCodeException(Exception innerException): Exception("این کد تخفیف قبلاً ثبت شده است.", innerException)
{

}
