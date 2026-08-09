using System;
using System.Threading;
using System.Threading.Tasks;
using CloudServiceStore.Application.Exceptions;
using CloudServiceStore.Application.Interfaces;
using CloudServiceStore.Domain.Entities;
using CloudServiceStore.Domain.Enums;
using CloudServiceStore.Domain.Interfaces;
using MediatR;

namespace CloudServiceStore.Application.Features.ControlPanel.Commands.GenerateControlPanelToken;

public class GenerateControlPanelTokenCommandHandler : IRequestHandler<GenerateControlPanelTokenCommand, string>
{
    private readonly IUnitOfWork _uow;
    private readonly IRepository<OrderRequest> _orderRepo;
    private readonly ICurrentUserService _currentUser;

    public GenerateControlPanelTokenCommandHandler(IUnitOfWork uow, IRepository<OrderRequest> orderRepo, ICurrentUserService currentUser)
    { _uow = uow; _orderRepo = orderRepo; _currentUser = currentUser; }

    public async Task<string> Handle(GenerateControlPanelTokenCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("Chưa đăng nhập");
        
        var order = await _orderRepo.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException("Đơn hàng không tồn tại.");
            
        if (order.UserId != userId)
            throw new UnauthorizedException("Bạn không có quyền thao tác trên đơn hàng này.");

        if (order.Status != OrderStatus.Paid)
            throw new ConflictException("Đơn hàng chưa thanh toán không thể truy cập Control Panel.");

        // Generate token and save
        order.ControlPanelToken = Guid.NewGuid().ToString("N");
        
        _orderRepo.Update(order);
        await _uow.SaveChangesAsync(cancellationToken);

        // Return a mock login URL with token
        var url = order.ControlPanelUrl ?? "https://cp.cloudservicestore.com";
        return $"{url}/login?token={order.ControlPanelToken}";
    }
}
