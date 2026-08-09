using System;
using System.Threading;
using System.Threading.Tasks;
using CloudServiceStore.Application.Exceptions;
using CloudServiceStore.Application.Features.ControlPanel.Commands.GenerateControlPanelToken;
using CloudServiceStore.Application.Interfaces;
using CloudServiceStore.Domain.Entities;
using CloudServiceStore.Domain.Enums;
using CloudServiceStore.Domain.Interfaces;
using Moq;
using Xunit;

namespace CloudServiceStore.Tests.Application.Features.ControlPanel;

public class GenerateControlPanelTokenCommandHandlerTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<OrderRequest>> _orderRepoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();

    private GenerateControlPanelTokenCommandHandler CreateHandler() => new(_uowMock.Object, _orderRepoMock.Object, _currentUserMock.Object);

    [Fact]
    public async Task Handle_OrderNotFound_ThrowsNotFoundException()
    {
        _currentUserMock.Setup(c => c.UserId).Returns(Guid.NewGuid());
        _orderRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrderRequest)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateHandler().Handle(new GenerateControlPanelTokenCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_OrderNotOwnedByUser_ThrowsUnauthorizedException()
    {
        _currentUserMock.Setup(c => c.UserId).Returns(Guid.NewGuid());
        _orderRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrderRequest { UserId = Guid.NewGuid() }); 

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateHandler().Handle(new GenerateControlPanelTokenCommand(Guid.NewGuid()), CancellationToken.None));
    }
    
    [Fact]
    public async Task Handle_OrderNotPaid_ThrowsConflictException()
    {
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        
        _currentUserMock.Setup(c => c.UserId).Returns(userId);
        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrderRequest { Id = orderId, UserId = userId, Status = OrderStatus.Pending }); 

        await Assert.ThrowsAsync<ConflictException>(() => CreateHandler().Handle(new GenerateControlPanelTokenCommand(orderId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ValidRequest_GeneratesToken()
    {
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var order = new OrderRequest { Id = orderId, UserId = userId, Status = OrderStatus.Paid, ControlPanelUrl = "https://cp.example.com" };
        
        _currentUserMock.Setup(c => c.UserId).Returns(userId);
        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var result = await CreateHandler().Handle(new GenerateControlPanelTokenCommand(orderId), CancellationToken.None);
        
        Assert.NotNull(result);
        Assert.NotNull(order.ControlPanelToken);
        _orderRepoMock.Verify(r => r.Update(order), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
