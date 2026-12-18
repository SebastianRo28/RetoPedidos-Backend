using FluentValidation;
using Pedidos.Application.Pedidos.Dtos;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;

namespace Pedidos.Application.Pedidos.Validators;


public abstract class PedidoCommandValidator<T> : AbstractValidator<T> where T : IPedidoCommand
{
    protected PedidoCommandValidator()
    {
        RuleFor(x => x.NumeroPedido)
            .NotEmpty().WithMessage("El número de pedido es obligatorio.")
            .MaximumLength(Pedido.NumeroPedidoMaxLength).WithMessage($"El número de pedido no puede superar {Pedido.NumeroPedidoMaxLength} caracteres.")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("El número de pedido solo admite letras, números y guiones.");

        RuleFor(x => x.Cliente)
            .NotEmpty().WithMessage("El cliente es obligatorio.")
            .MaximumLength(Pedido.ClienteMaxLength).WithMessage($"El cliente no puede superar {Pedido.ClienteMaxLength} caracteres.");

        RuleFor(x => x.Fecha)
            .NotEqual(default(DateOnly)).WithMessage("La fecha es obligatoria.")
            .GreaterThanOrEqualTo(new DateOnly(2000, 1, 1)).WithMessage("La fecha no es válida.");

        RuleFor(x => x.Total)
            .GreaterThan(0).WithMessage("El total del pedido debe ser mayor a 0.")
            .LessThanOrEqualTo(Pedido.TotalMaximo).WithMessage($"El total no puede superar {Pedido.TotalMaximo:N2}.")
            .PrecisionScale(10, 2, ignoreTrailingZeros: true).WithMessage("El total admite como máximo 2 decimales.");

        RuleFor(x => x.Estado)
            .NotEmpty().WithMessage("El estado es obligatorio.")
            .Must(EsEstadoValido)
            .WithMessage($"El estado debe ser uno de: {string.Join(", ", Enum.GetNames<EstadoPedido>())}.");
    }

    internal static bool EsEstadoValido(string? estado) =>
        !string.IsNullOrWhiteSpace(estado)
        && !int.TryParse(estado, out _) // evita que "1" o "99" pasen como enum
        && Enum.TryParse<EstadoPedido>(estado, ignoreCase: true, out var r)
        && Enum.IsDefined(r);
}

public sealed class CrearPedidoRequestValidator : PedidoCommandValidator<CrearPedidoRequest>;

public sealed class ActualizarPedidoRequestValidator : PedidoCommandValidator<ActualizarPedidoRequest>;

public sealed class PedidoQueryParamsValidator : AbstractValidator<PedidoQueryParams>
{
    private static readonly string[] CamposOrden = ["numeroPedido", "cliente", "fecha", "total", "estado"];

    public PedidoQueryParamsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");
        RuleFor(x => x.Search).MaximumLength(150);
        RuleFor(x => x.Estado)
            .Must(e => string.IsNullOrWhiteSpace(e) || PedidoCommandValidator<CrearPedidoRequest>.EsEstadoValido(e))
            .WithMessage("El estado de filtro no es válido.");
        RuleFor(x => x.SortBy)
            .Must(s => string.IsNullOrWhiteSpace(s) || CamposOrden.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Solo se puede ordenar por: {string.Join(", ", CamposOrden)}.");
        RuleFor(x => x.SortDir)
            .Must(s => string.IsNullOrWhiteSpace(s) || s.Equals("asc", StringComparison.OrdinalIgnoreCase) || s.Equals("desc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("La dirección de orden debe ser 'asc' o 'desc'.");
        RuleFor(x => x.FechaHasta)
            .Must((x, hasta) => x.FechaDesde is null || hasta is null || x.FechaDesde <= hasta)
            .WithMessage("La fecha hasta no puede ser menor a la fecha desde.");
    }
}
