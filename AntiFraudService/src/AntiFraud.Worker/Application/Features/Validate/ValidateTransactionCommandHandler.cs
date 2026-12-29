using MediatR;
using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;
using AntiFraud.Worker.Domain.Repositories;
using AntiFraud.Worker.Domain.Services.AntiFraud;
using AntiFraud.Worker.Domain.Services.Messaging;

namespace AntiFraud.Worker.Application.Features.Validate;

public sealed class ValidateTransactionCommandHandler
    : IRequestHandler<ValidateTransactionCommand, TransactionValidationResult>
{
    private readonly IFraudAssessmentRepository _assessmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly AntiFraudRuleService _antiFraudRuleService;
    private readonly IEventPublisher _eventPublisher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ValidateTransactionCommandHandler> _logger;

    public ValidateTransactionCommandHandler(
        IFraudAssessmentRepository assessmentRepository,
        IUnitOfWork unitOfWork,
        AntiFraudRuleService antiFraudRuleService,
        IEventPublisher eventPublisher,
        TimeProvider timeProvider,
        ILogger<ValidateTransactionCommandHandler> logger
    )
    {
        _assessmentRepository = assessmentRepository;
        _unitOfWork = unitOfWork;
        _antiFraudRuleService = antiFraudRuleService;
        _eventPublisher = eventPublisher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TransactionValidationResult> Handle(
        ValidateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        if (await _assessmentRepository.ExistsAsync(request.TransactionId, cancellationToken))
        {
            _logger.LogInformation(
                "Fraud assessment already exists for transaction {TransactionId}; skipping redelivery.",
                request.TransactionId
            );
            return new TransactionValidationResult
            {
                Skipped = true,
                TransactionId = request.TransactionId,
                Status = request.Status,
                RejectionReason = null,
            };
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var dayStartUtc = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);
        var dayEndUtc = dayStartUtc.AddDays(1);

        var accumulatedDailyTotal = await _assessmentRepository.GetDailyTotalAsync(
            request.SourceAccountId,
            request.TransferType,
            dayStartUtc,
            dayEndUtc,
            cancellationToken
        );

        var evaluation = _antiFraudRuleService.Evaluate(
            request.Amount,
            accumulatedDailyTotal,
            request.TransferType
        );

        var assessment = FraudAssessment.Create(
            request.TransactionId,
            request.SourceAccountId,
            request.Amount,
            request.TransferType,
            evaluation.Status,
            request.OccurredAtUtc,
            now,
            evaluation.RejectionReason
        );

        await _assessmentRepository.AddAsync(assessment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await _eventPublisher.PublishTransactionValidatedAsync(
                new TransactionValidatedEvent
                {
                    TransactionId = assessment.TransactionId,
                    Status = assessment.Status,
                    RejectionReason = assessment.RejectionReason,
                },
                cancellationToken
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish transactions.validated event for transaction {TransactionId}.",
                assessment.TransactionId
            );
        }

        return new TransactionValidationResult
        {
            Skipped = false,
            TransactionId = assessment.TransactionId,
            Status = assessment.Status,
            RejectionReason = assessment.RejectionReason,
        };
    }
}
