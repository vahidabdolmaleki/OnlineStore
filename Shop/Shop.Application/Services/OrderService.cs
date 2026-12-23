using Shop.Application.DTOs;
using Shop.Application.DTOs.Orders;
using Shop.Application.Helpers;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Domain.Enums;
using Shop.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Shop.Application.Services;

public class OrderService(IUnitOfWork uow, IPaymentFinalizer paymentFinalizer) : IOrderService
{

    public async Task<PagedOrderResultDto> GetOrdersAsync(OrderFilterDto filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        // اعتبارسنجی مقادیر صفحه‌بندی
        if (filter.PageNumber < 1) filter.PageNumber = 1;
        if (filter.PageSize is < 1 or > 100) filter.PageSize = 20;

        // تبدیل تاریخ‌های شمسی در صورت پر بودن
        DateTime? fromUtc = null;
        DateTime? toExclusiveUtc = null;

        if (!string.IsNullOrWhiteSpace(filter.FromDate))
        {
            fromUtc = PersianOrderDate.StartOfDayUtc(filter.FromDate);
        }

        if (!string.IsNullOrWhiteSpace(filter.ToDate))
        {
            toExclusiveUtc = PersianOrderDate.StartOfNextDayUtc(filter.ToDate);
        }

        if (fromUtc.HasValue && toExclusiveUtc.HasValue && fromUtc.Value >= toExclusiveUtc.Value)
        {
            throw new ArgumentException("تاریخ شروع نمی‌تواند بزرگتر یا مساوی تاریخ پایان باشد.");
        }

        var status = filter.Status;
        var paymentStatus = filter.PaymentStatus;
        var searchTerm = filter.SearchTerm?.Trim();

        // فیلتر پویا: هر شرطی که null یا خالی باشد، شرطش true شده و نادیده گرفته می‌شود
        var orders = await uow.Repository<Order>().GetAsync(o =>
            o.IsActive &&
            (!status.HasValue || o.Status == status.Value) &&
            (!paymentStatus.HasValue || o.PaymentStatus == paymentStatus.Value) &&
            (!fromUtc.HasValue || o.OrderDateUtc >= fromUtc.Value) &&
            (!toExclusiveUtc.HasValue || o.OrderDateUtc < toExclusiveUtc.Value) &&
            (string.IsNullOrWhiteSpace(searchTerm) ||
                o.OrderNumber.Contains(searchTerm) ||
                o.ReceiverName.Contains(searchTerm) ||
                o.ReceiverPhone.Contains(searchTerm) ||
                (o.TrackingCode != null && o.TrackingCode.Contains(searchTerm)))
        );

        var totalCount = orders.Count();

        var items = orders
            .OrderByDescending(o => o.OrderDateUtc)
            .ThenByDescending(o => o.Id)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(o => new OrderListDto
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                CustomerName = o.ReceiverName,
                Status = o.Status,
                PaymentStatus = o.PaymentStatus,
                FinalAmount = o.FinalAmount,
                OrderDateUtc = o.OrderDateUtc
            })
            .ToList();

        return new PagedOrderResultDto
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize
        };
    }

    public async Task<int> CheckoutAsync(int personId, CheckoutDto checkoutDto)
    {
        if (personId <= 0)
            throw new ArgumentException("شناسه کاربر نامعتبر است.");

        ArgumentNullException.ThrowIfNull(checkoutDto);

        if (checkoutDto.AddressId <= 0)
            throw new ArgumentException("شناسه آدرس نامعتبر است.");

        // ---------- ۱. آدرس و جزئیات آن ----------
        var addresses = await uow.Repository<Address>()
            .GetAsync(x => x.Id == checkoutDto.AddressId && x.PersonId == personId);

        var address = addresses.FirstOrDefault();

        if (address is null)
            throw new InvalidOperationException("آدرس انتخاب‌شده پیدا نشد یا متعلق به شما نیست.");

        if (string.IsNullOrWhiteSpace(address.ReceiverName) ||
            string.IsNullOrWhiteSpace(address.ReceiverPhone))
            throw new InvalidOperationException("نام و شماره تماس گیرنده باید در آدرس ثبت شده باشد.");

        var addressDetailsList = await uow.Repository<AddressDetails>()
            .GetAsync(x => x.Id == address.AddressDetailsId);

        var addressDetails = addressDetailsList.FirstOrDefault();

        if (addressDetails is null)
            throw new InvalidOperationException("جزئیات آدرس انتخاب‌شده پیدا نشد.");

        // ---------- ۲. نام استان و شهر از StateCity ----------
        var cityList = await uow.Repository<StateCity>()
            .GetAsync(x => x.Id == addressDetails.StateCityId);

        var city = cityList.FirstOrDefault();

        if (city is null)
            throw new InvalidOperationException("شهر انتخاب‌شده در سیستم یافت نشد.");

        string stateTitle = string.Empty;

        if (city.ParentId.HasValue)
        {
            var stateList = await uow.Repository<StateCity>()
                .GetAsync(x => x.Id == city.ParentId.Value);

            stateTitle = stateList.FirstOrDefault()?.Title ?? string.Empty;
        }

        var shippingAddress = string.Join("، ", new List<string>
    {
        stateTitle,
        city.Title,
        addressDetails.Street,
        addressDetails.Alley,
        string.IsNullOrWhiteSpace(addressDetails.Number) ? null : $"پلاک {addressDetails.Number}",
        string.IsNullOrWhiteSpace(addressDetails.Unit) ? null : $"واحد {addressDetails.Unit}"
    }
        .Where(x => !string.IsNullOrWhiteSpace(x)));

        // ---------- ۳. سبد خرید و اقلام آن ----------
        var baskets = await uow.Repository<ShoppingBasket>()
            .GetAsync(x => x.PersonId == personId);

        var basket = baskets.OrderByDescending(x => x.UpdatedAtUtc).FirstOrDefault();

        if (basket is null)
            throw new InvalidOperationException("سبد خرید شما خالی است.");

        var basketItems = await uow.Repository<ShoppingBasketItem>()
            .GetAsync(x => x.ShoppingBasketId == basket.Id);

        if (basketItems.Count == 0)
            throw new InvalidOperationException("سبد خرید شما خالی است.");

        if (basketItems.Any(x =>
                x.Quantity <= 0 ||
                x.ProductId <= 0 ||
                x.ProductVariantId <= 0))
            throw new InvalidOperationException("یکی از اقلام سبد خرید اطلاعات نامعتبر دارد.");

        // ---------- ۴. دریافت اطلاعات قیمت روز محصولات و تنوع‌ها ----------
        var productIds = basketItems.Select(x => x.ProductId).Distinct().ToArray();
        var variantIds = basketItems.Select(x => x.ProductVariantId).Distinct().ToArray();

        var products = await uow.Repository<Product>()
            .GetAsync(x => productIds.Contains(x.Id));

        var variants = await uow.Repository<ProductVariant>()
            .GetAsync(x => variantIds.Contains(x.Id));

        var productsById = products.ToDictionary(x => x.Id);
        var variantsById = variants.ToDictionary(x => x.Id);

        // ---------- ۵. بررسی و کنترل موجودی در انبارها ----------
        var inventories = await uow.Repository<WarehouseInventory>()
            .GetAsync(x => productIds.Contains(x.ProductId) && variantIds.Contains(x.ProductVariantId));

        var inventoryMap = inventories
            .GroupBy(x => (x.ProductId, x.ProductVariantId))
            .ToDictionary(
                g => g.Key,
                g => g.ToList()
            );

        foreach (var item in basketItems)
        {
            if (!productsById.TryGetValue(item.ProductId, out var product))
                throw new InvalidOperationException($"محصول با شناسه {item.ProductId} پیدا نشد یا غیرفعال شده است.");

            if (!variantsById.TryGetValue(item.ProductVariantId, out var variant) || variant.ProductId != product.Id)
                throw new InvalidOperationException($"تنوع انتخاب‌شده برای محصول «{product.Name}» معتبر نیست.");

            var key = (item.ProductId, item.ProductVariantId);
            if (!inventoryMap.TryGetValue(key, out var itemInventories))
                throw new InvalidOperationException($"هیچ موجودی انباری برای محصول «{product.Name} - {variant.VariantName}» یافت نشد.");

            int totalAvailable = itemInventories.Sum(inv => inv.AvailableQuantity);
            if (totalAvailable < item.Quantity)
                throw new InvalidOperationException($"موجودی محصول «{product.Name} - {variant.VariantName}» کافی نیست. (موجودی: {totalAvailable}، درخواستی: {item.Quantity})");
        }

        // ---------- ۶. ساخت موجودیت سفارش ----------
        var order = new Order
        {
            OrderNumber = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            PersonId = personId,
            AddressId = address.Id,
            Description = checkoutDto.Description,
            ReceiverName = address.ReceiverName!,
            ReceiverPhone = address.ReceiverPhone!,
            ShippingAddress = shippingAddress,
            PostalCode = addressDetails.PostalCode,
            DiscountAmount = 0,
            ShippingAmount = 0,
            TaxAmount = 0,
            IsActive = true
        };

        decimal subTotal = 0;

        // ---------- ۷. پردازش اقلام و افزودن به سفارش بدون کسر موجودی ----------
        foreach (var basketItem in basketItems)
        {
            var product = productsById[basketItem.ProductId];
            var variant = variantsById[basketItem.ProductVariantId];

            decimal currentPrice = product.Price;
            decimal lineTotal = currentPrice * basketItem.Quantity;
            subTotal += lineTotal;

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductVariantId = variant.Id,
                ProductName = product.Name,
                ProductCode = product.Code,
                VariantName = variant.VariantName,
                Sku = variant.Sku,
                Quantity = basketItem.Quantity,
                UnitPrice = currentPrice,
                DiscountAmount = 0,
                TaxAmount = 0,
                TotalPrice = lineTotal,
                IsActive = true
            });
        }

        order.SubTotal = subTotal;
        if (!string.IsNullOrWhiteSpace(checkoutDto.CouponCode))
        {
            var couponCode = checkoutDto.CouponCode.Trim().ToUpperInvariant();
            var now = DateTime.UtcNow;

            var coupons = await uow.Repository<Coupon>().GetAsync(c =>
                c.Code == couponCode &&
                c.IsActive &&
                c.IsPublic);

            var matches = coupons.Take(2).ToList();

            if (matches.Count != 1)
                throw new InvalidOperationException("کد تخفیف معتبر نیست.");

            var coupon = matches[0];

            if (now < coupon.StartDateUtc || now >= coupon.EndDateUtc)
                throw new InvalidOperationException("کد تخفیف در حال حاضر قابل استفاده نیست.");

            if (coupon.MinOrderAmount is decimal minimum && subTotal < minimum)
                throw new InvalidOperationException(
                    "مبلغ کالاهای سفارش به حداقل مبلغ لازم برای این کد تخفیف نرسیده است.");

            if (coupon.UsageLimit is int limit && coupon.UsageCount >= limit)
                throw new InvalidOperationException("ظرفیت استفاده از این کد تخفیف تکمیل شده است.");

            if (coupon.UsageLimitPerPerson is int personLimit)
            {
                var paidOrders = await uow.Repository<Order>().GetAsync(o =>
                    o.PersonId == personId &&
                    o.CouponId == coupon.Id &&
                    o.PaymentStatus == PaymentStatus.Paid);

                if (paidOrders.Count >= personLimit)
                    throw new InvalidOperationException(
                        "سقف استفاده شما از این کد تخفیف تکمیل شده است.");
            }

            decimal discount = coupon.Type switch
            {
                CouponType.Percentage when coupon.Value > 0 && coupon.Value <= 100
                    => subTotal * (coupon.Value / 100m),

                CouponType.FixedAmount when coupon.Value > 0
                    => coupon.Value,

                _ => throw new InvalidOperationException("تنظیمات کد تخفیف معتبر نیست.")
            };

            if (coupon.MaxDiscountAmount is decimal maximum)
            {
                if (maximum <= 0)
                    throw new InvalidOperationException("سقف مبلغ کد تخفیف معتبر نیست.");

                discount = Math.Min(discount, maximum);
            }

            order.CouponId = coupon.Id;
            order.DiscountAmount = Math.Floor(Math.Min(discount, subTotal));
        }

        order.FinalAmount = order.SubTotal
                          - order.DiscountAmount
                          + order.ShippingAmount
                          + order.TaxAmount;

        // ---------- ۸. ثبت در دیتابیس و پاک‌سازی سبد خرید ----------
        await uow.Repository<Order>().AddAsync(order);

        foreach (var basketItem in basketItems)
            uow.Repository<ShoppingBasketItem>().Delete(basketItem);

        await uow.CompleteAsync();

        return order.Id;
    }

    public async Task MarkPaidAsync(int orderId, PaymentMethod method, string? referenceId = null)
    {
        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new ArgumentException(
                "شماره مرجع پرداخت الزامی است.");
        }

        await paymentFinalizer.FinalizeAsync(
            orderId,
            method,
            referenceId);
    }


    public async Task MarkShippedAsync(int orderId, string trackingCode, string courierName)
    {
        if (string.IsNullOrWhiteSpace(trackingCode) ||
            string.IsNullOrWhiteSpace(courierName))
        {
            throw new InvalidOperationException(
                "کد رهگیری و نام شرکت حمل الزامی است.");
        }

        trackingCode = trackingCode.Trim();
        courierName = courierName.Trim();

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                var order = await uow.Repository<Order>()
                    .GetFirstOrDefaultAsync(x => x.Id == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("سفارش یافت نشد.");

                if (order.PaymentStatus != PaymentStatus.Paid)
                    throw new InvalidOperationException(
                        "سفارش هنوز پرداخت نشده است.");

                var shippingRepository = uow.Repository<Shipping>();

                var existingShipping = await shippingRepository
                    .GetFirstOrDefaultAsync(x => x.OrderId == orderId && x.IsActive);

                // درخواست یکسان بلافاصله پس از ثبت ارسال، بستهٔ دوم نمی‌سازد.
                if (order.Status == OrderStatus.Shipped &&
                    existingShipping?.TrackingNumber == trackingCode &&
                    existingShipping?.CarrierName == courierName)
                {
                    return;
                }

                if (order.Status is not (
                    OrderStatus.Confirmed or
                    OrderStatus.Processing or
                    OrderStatus.ReadyToShip))
                {
                    throw new InvalidOperationException(
                        "وضعیت فعلی سفارش اجازه ثبت ارسال را نمی‌دهد.");
                }

                if (existingShipping is not null)
                    throw new InvalidOperationException(
                        "برای این سفارش قبلاً یک رکورد ارسال ثبت شده است.");

                var now = DateTime.UtcNow;

                await shippingRepository.AddAsync(new Shipping
                {
                    OrderId = order.Id,
                    CarrierName = courierName,
                    TrackingNumber = trackingCode,
                    Status = ShippingStatus.Shipped,
                    Cost = order.ShippingAmount,
                    ShippedAtUtc = now,
                    IsActive = true
                });

                // برای سازگاری با APIهای فعلی، خلاصهٔ ارسال روی سفارش هم می‌ماند.
                order.Status = OrderStatus.Shipped;
                order.TrackingCode = trackingCode;
                order.CourierName = courierName;
                order.ShippedAtUtc = now;

                await uow.Repository<OrderStatusHistory>()
                    .AddAsync(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Shipped,
                        Description = "ارسال سفارش ثبت شد.",
                        IsActive = true
                    });

                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable);
    }

    public async Task UndoShipmentAsync(
    int orderId, string? reason, int changedByPersonId)
    {
        if (orderId <= 0)
            throw new InvalidOperationException("شناسه سفارش نامعتبر است.");

        if (changedByPersonId <= 0)
            throw new InvalidOperationException("شناسه مدیر نامعتبر است.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("دلیل اصلاح ثبت ارسال الزامی است.");

        var description = $"ثبت ارسال سفارش اصلاح شد. دلیل: {reason.Trim()}";

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                token.ThrowIfCancellationRequested();

                var order = await uow.Repository<Order>()
                    .GetFirstOrDefaultAsync(x => x.Id == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("سفارش یافت نشد.");

                if (order.Status != OrderStatus.Shipped || order.DeliveredAtUtc.HasValue)
                    throw new InvalidOperationException(
                        "فقط ثبت ارسال سفارش ارسال‌شده‌ای که تحویل نشده قابل اصلاح است.");

                var shippingRepository = uow.Repository<Shipping>();

                var activeRows = (await shippingRepository.GetAsync(
                    x => x.OrderId == orderId && x.IsActive))
                    .Take(2)
                    .ToList();

                if (activeRows.Count != 1)
                    throw new InvalidOperationException(
                        "برای اصلاح ثبت ارسال، سفارش باید دقیقاً یک مرسوله فعال داشته باشد.");

                var shippingId = activeRows[0].Id;
                var shipping = await shippingRepository.GetFirstOrDefaultAsync(
                    x => x.Id == shippingId && x.OrderId == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("مرسوله یافت نشد.");

                if (shipping.Status != ShippingStatus.Shipped ||
                    shipping.DeliveredAtUtc.HasValue)
                {
                    throw new InvalidOperationException(
                        "وضعیت فعلی مرسوله اجازه اصلاح ثبت ارسال را نمی‌دهد.");
                }

                var now = DateTime.UtcNow;

                order.Status = OrderStatus.ReadyToShip;
                order.TrackingCode = null;
                order.CourierName = null;
                order.ShippedAtUtc = null;
                order.EditDateUtc = now;

                shipping.IsActive = false;
                shipping.EditDateUtc = now;

                await uow.Repository<OrderStatusHistory>()
                    .AddAsync(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.ReadyToShip,
                        Description = description,
                        ChangedByPersonId = changedByPersonId,
                        CreateDateUtc = now,
                        IsActive = true
                    });

                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable);
    }

    public async Task MarkDeliveredAsync(int orderId)
    {
        if (orderId <= 0)
            throw new InvalidOperationException("شناسه سفارش نامعتبر است.");

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                token.ThrowIfCancellationRequested();

                var order = await uow.Repository<Order>()
                    .GetFirstOrDefaultAsync(x => x.Id == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("سفارش یافت نشد.");

                if (order.Status is not (OrderStatus.Shipped or OrderStatus.Delivered))
                    throw new InvalidOperationException(
                        "فقط سفارش ارسال‌شده را می‌توان تحویل‌شده ثبت کرد.");

                var shippingRepository = uow.Repository<Shipping>();

                var rows = (await shippingRepository.GetAsync(
                        x => x.OrderId == orderId && x.IsActive))
                    .Take(2)
                    .ToList();

                if (rows.Count == 0)
                    throw new InvalidOperationException(
                        "برای این سفارش هنوز مرسوله‌ای ثبت نشده است.");

                if (rows.Count > 1)
                    throw new InvalidOperationException(
                        "این سفارش چند مرسوله دارد و بسته باید جداگانه مشخص شود.");

                var shippingId = rows[0].Id;
                var shipping = await shippingRepository.GetFirstOrDefaultAsync(
                    x => x.Id == shippingId && x.IsActive)
                    ?? throw new InvalidOperationException("مرسوله یافت نشد.");

                // تکرار درخواست موفق، زمان تحویل یا تاریخچه را تغییر نمی‌دهد.
                if (order.Status == OrderStatus.Delivered &&
                    shipping.Status == ShippingStatus.Delivered)
                {
                    return;
                }

                if (order.Status != OrderStatus.Shipped ||
                    shipping.Status is not (ShippingStatus.Shipped or ShippingStatus.InTransit))
                {
                    throw new InvalidOperationException(
                        "وضعیت فعلی سفارش یا مرسوله اجازه ثبت تحویل را نمی‌دهد.");
                }

                var now = DateTime.UtcNow;

                order.Status = OrderStatus.Delivered;
                order.DeliveredAtUtc = now;
                shipping.StatusBeforeDelivery = shipping.Status;
                shipping.Status = ShippingStatus.Delivered;
                shipping.DeliveredAtUtc = now;


                await uow.Repository<OrderStatusHistory>()
                    .AddAsync(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Delivered,
                        Description = "تحویل سفارش به مشتری ثبت شد.",
                        IsActive = true
                    });

                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable);
    }
    public async Task UndoDeliveryAsync(int orderId, string? reason, int changedByPersonId)
    {
        if (orderId <= 0)
            throw new InvalidOperationException("شناسه سفارش نامعتبر است.");

        if (changedByPersonId <= 0)
            throw new InvalidOperationException("شناسه مدیر نامعتبر است.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("دلیل اصلاح ثبت تحویل الزامی است.");

        var description = $"ثبت تحویل سفارش اصلاح شد. دلیل: {reason.Trim()}";

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                token.ThrowIfCancellationRequested();

                var order = await uow.Repository<Order>()
                    .GetFirstOrDefaultAsync(x => x.Id == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("سفارش یافت نشد.");

                if (order.Status != OrderStatus.Delivered)
                    throw new InvalidOperationException(
                        "فقط ثبت تحویل سفارش تحویل‌شده را می‌توان برگرداند.");

                var shippingRepository = uow.Repository<Shipping>();

                var rows = (await shippingRepository.GetAsync(
                        x => x.OrderId == orderId && x.IsActive))
                    .Take(2)
                    .ToList();

                if (rows.Count == 0)
                    throw new InvalidOperationException(
                        "برای این سفارش هنوز مرسوله‌ای ثبت نشده است.");

                if (rows.Count > 1)
                    throw new InvalidOperationException(
                        "این سفارش چند مرسوله دارد و بسته باید جداگانه مشخص شود.");

                var shippingId = rows[0].Id;
                var shipping = await shippingRepository.GetFirstOrDefaultAsync(
                    x => x.Id == shippingId && x.OrderId == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("مرسوله یافت نشد.");

                if (shipping.Status != ShippingStatus.Delivered)
                    throw new InvalidOperationException(
                        "وضعیت فعلی مرسوله اجازه برگشت ثبت تحویل را نمی‌دهد.");

                if (shipping.StatusBeforeDelivery is not ShippingStatus previousStatus)
                    throw new InvalidOperationException(
                        "وضعیت مرسوله پیش از ثبت تحویل در دسترس نیست.");

                if (previousStatus is not (ShippingStatus.Shipped or ShippingStatus.InTransit))
                    throw new InvalidOperationException(
                        "وضعیت ذخیره‌شده مرسوله پیش از تحویل معتبر نیست.");

                order.Status = OrderStatus.Shipped;
                order.DeliveredAtUtc = null;

                shipping.Status = previousStatus;
                shipping.DeliveredAtUtc = null;
                shipping.StatusBeforeDelivery = null;

                await uow.Repository<OrderStatusHistory>()
                    .AddAsync(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Shipped,
                        Description = description,
                        ChangedByPersonId = changedByPersonId,
                        CreateDateUtc = DateTime.UtcNow,
                        IsActive = true
                    });

                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable);
    }


    public async Task UpdateOrderStatusAsync(int orderId, OrderStatus newStatus)
    {
        if (orderId <= 0)
            throw new InvalidOperationException("شناسه سفارش نامعتبر است.");

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                token.ThrowIfCancellationRequested();

                var order = await uow.Repository<Order>()
                    .GetFirstOrDefaultAsync(x => x.Id == orderId && x.IsActive)
                    ?? throw new InvalidOperationException("سفارش یافت نشد.");

                if (newStatus is not (OrderStatus.Processing or OrderStatus.ReadyToShip))
                    throw new InvalidOperationException(
                        "این مسیر فقط برای تغییر وضعیت آماده‌سازی سفارش است.");

                if (order.PaymentStatus != PaymentStatus.Paid)
                    throw new InvalidOperationException("سفارش هنوز پرداخت نشده است.");

                // تکرار درخواست، تاریخچهٔ جدید نمی‌سازد.
                if (order.Status == newStatus)
                    return;

                var allowed = (order.Status, newStatus) is
                    (OrderStatus.Confirmed, OrderStatus.Processing) or
                    (OrderStatus.Processing, OrderStatus.ReadyToShip);

                if (!allowed)
                    throw new InvalidOperationException(
                        "تغییر وضعیت از وضعیت فعلی به وضعیت درخواستی مجاز نیست.");

                order.Status = newStatus;

                await uow.Repository<OrderStatusHistory>()
                    .AddAsync(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = newStatus,
                        Description = newStatus == OrderStatus.Processing
                            ? "آماده‌سازی سفارش شروع شد."
                            : "سفارش آماده ارسال شد.",
                        IsActive = true
                    });

                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable);
    }


    public async Task<OrderDetailsDto> GetOrderDetailsAsync(int orderId)
    {
        var order = await uow.Repository<Order>().GetByIdAsync(orderId)
            ?? throw new InvalidOperationException("سفارش یافت نشد.");

        var items = await uow.Repository<OrderItem>().GetAsync(x => x.OrderId == orderId && x.IsActive);
        return new OrderDetailsDto
        {
            OrderNumber = order.OrderNumber,
            Items = items.OrderBy(x => x.Id).Select(x => new OrderLineDto(x.ProductName, x.ProductCode,
                x.VariantName, x.Quantity, x.UnitPrice, x.TotalPrice)).ToArray(),
            Id = order.Id,
            PersonId = order.PersonId,
            Status = order.Status.ToString(),
            PaymentStatus = order.PaymentStatus.ToString(),
            TrackingCode = order.TrackingCode,
            CourierName = order.CourierName,
            OrderDateUtc = order.OrderDateUtc,
            FinalAmount = order.FinalAmount
        };
    }

    public async Task UpdateShippingInfoAsync(int orderId, UpdateShippingDto updateDto)
    {
        if (orderId <= 0)
            throw new InvalidOperationException("شناسه سفارش نامعتبر است.");

        if (updateDto is null ||
            string.IsNullOrWhiteSpace(updateDto.TrackingCode) ||
            string.IsNullOrWhiteSpace(updateDto.CourierName))
        {
            throw new InvalidOperationException(
                "کد رهگیری و نام شرکت حمل الزامی است.");
        }

        var trackingCode = updateDto.TrackingCode.Trim();
        var courierName = updateDto.CourierName.Trim();

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                token.ThrowIfCancellationRequested();

                var order = await uow.Repository<Order>()
                    .GetFirstOrDefaultAsync(x => x.Id == orderId && x.IsActive)
                    ?? throw new InvalidOperationException(
                        "سفارش مورد نظر یافت نشد.");

                var shippingRepository = uow.Repository<Shipping>();

                // GetAsync بدون Tracking است؛ از آن فقط برای تشخیص بسته استفاده می‌کنیم.
                var rows = (await shippingRepository.GetAsync(
                    x => x.OrderId == orderId && x.IsActive))
                    .Take(2)
                    .ToList();

                if (rows.Count == 0)
                    throw new InvalidOperationException(
                        "برای این سفارش هنوز مرسوله‌ای ثبت نشده است.");

                if (rows.Count > 1)
                    throw new InvalidOperationException(
                        "این سفارش چند مرسوله دارد و بسته باید جداگانه مشخص شود.");

                var shippingId = rows[0].Id;
                var shipping = await shippingRepository.GetFirstOrDefaultAsync(
                    x => x.Id == shippingId && x.IsActive)
                    ?? throw new InvalidOperationException(
                        "مرسوله مورد نظر یافت نشد.");

                shipping.TrackingNumber = trackingCode;
                shipping.CarrierName = courierName;
                shipping.EditDateUtc = DateTime.UtcNow;
                // برای سازگاری با APIهای فعلی، خلاصهٔ سفارش هم به‌روز می‌شود.
                order.TrackingCode = trackingCode;
                order.CourierName = courierName;
                order.EditDateUtc = DateTime.UtcNow;
                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable);
    }

}
