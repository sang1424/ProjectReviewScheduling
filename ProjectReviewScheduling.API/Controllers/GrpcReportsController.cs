using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectReviewScheduling.API.GrpcClient;

namespace ProjectReviewScheduling.API.Controllers
{
    [ApiController]
    [Route("api/grpc-reports")]
    [Authorize]
    public class GrpcReportsController : ControllerBase
    {
        private readonly ReviewReportService.ReviewReportServiceClient _grpcClient;
        private readonly ILogger<GrpcReportsController> _logger;

        public GrpcReportsController(ReviewReportService.ReviewReportServiceClient grpcClient,
            ILogger<GrpcReportsController> logger)
        {
            _grpcClient = grpcClient;
            _logger = logger;
        }

        [HttpGet("rounds/{reviewRoundId}/report")]
        public async Task<IActionResult> GetRoundReport(Guid reviewRoundId)
        {
            try
            {
                var reply = await _grpcClient.GetRoundReportAsync(
                    new GetRoundReportRequest { ReviewRoundId = reviewRoundId.ToString() });
                return Ok(new { Success = true, Source = "gRPC", Data = reply });
            }
            catch (Grpc.Core.RpcException ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Status.Detail });
            }
        }

        [HttpGet("rounds/{reviewRoundId}/workload")]
        public async Task<IActionResult> GetLecturerWorkload(Guid reviewRoundId)
        {
            try
            {
                var reply = await _grpcClient.GetLecturerWorkloadAsync(
                    new GetLecturerWorkloadRequest { ReviewRoundId = reviewRoundId.ToString() });
                return Ok(new { Success = true, Source = "gRPC", Data = reply.Items });
            }
            catch (Grpc.Core.RpcException ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Status.Detail });
            }
        }

        [HttpGet("rounds/{reviewRoundId}/status")]
        public async Task<IActionResult> GetSchedulingStatus(Guid reviewRoundId)
        {
            try
            {
                var reply = await _grpcClient.GetSchedulingStatusAsync(
                    new GetSchedulingStatusRequest { ReviewRoundId = reviewRoundId.ToString() });
                return Ok(new { Success = true, Source = "gRPC", Data = reply });
            }
            catch (Grpc.Core.RpcException ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Status.Detail });
            }
        }
    }
}
