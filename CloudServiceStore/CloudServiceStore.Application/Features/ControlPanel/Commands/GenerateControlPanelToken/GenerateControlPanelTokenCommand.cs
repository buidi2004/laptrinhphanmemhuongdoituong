using System;
using MediatR;

namespace CloudServiceStore.Application.Features.ControlPanel.Commands.GenerateControlPanelToken;

public record GenerateControlPanelTokenCommand(Guid OrderId) : IRequest<string>;
