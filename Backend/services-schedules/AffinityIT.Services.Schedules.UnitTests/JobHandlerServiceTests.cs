using AffinityIT.Core.Models.Errors;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Enums;
using AffinityIT.Services.Schedules.Services;
using AffinityIT.Tools.Tests.Extensions;
using NSubstitute;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AffinityIT.Services.Schedules.UnitTests.Services;

public class JobHandlerServiceTests : TestBase
{
    private readonly JobHandlerService _uut;
    private readonly ITestOutputHelper _testOutputHelper;

    public JobHandlerServiceTests(ITestOutputHelper testOutputHelper)
    {
        _testOutputHelper = testOutputHelper;
        _uut = new(JobHandlerRepositoryMock, SchedulesRepositoryMock, JobHandlerClientServiceMock, SchedulesDaprServiceMock);
    }

    [Fact]
    public async Task HandleJob_MissingJob_LogToDbCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();

        var error = new Error("Job not Found", HttpStatusCode.NotFound, "The specified job does not exist.", "Not Found");

        JobHandlerRepositoryMock.GetJob(id, CancellationToken.None)
            .Returns(Result<Job>.Failure(error));

        var logExpectation = new Log
        {
            JobId = id,
            LogType = LogType.Error,
            Message = error.Message
        };

        //Act
        await _uut.HandleJob(id, CancellationToken.None);

        //Assert
        await JobHandlerRepositoryMock
            .Received(1)
            .LogToDb
            (
                ArgEx.IsEquivalentTo(logExpectation, opt => opt
                    .Excluding(x => x.LoggedAt),
                        _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task HandleJob_JobDataNotFilled_LogToDbCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();

        var data = JsonSerializer.Serialize(new { });

        var job = new Job
        {
            Id = id,
            Name = "Job Data Not Filled Test",
            Schedule = "@midnight",
            Data = data,
            CreatedBy = Guid.NewGuid()
        };

        JobHandlerRepositoryMock.GetJob(id, CancellationToken.None)
            .Returns(Result<Job>.Success(job));

        var logExpectation = new Log
        {
            JobId = id,
            LogType = LogType.Error,
            Message = "JobData is empty"
        };

        //Act
        await _uut.HandleJob(id, CancellationToken.None);

        //Assert
        await JobHandlerRepositoryMock
            .Received(1)
            .LogToDb
            (
                ArgEx.IsEquivalentTo(logExpectation, opt => opt
                    .Excluding(x => x.LoggedAt),
                        _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task HandleJob_TestJobSucceeds_LogToDbCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        string message = "Test Message";

        var job = new Job
        {
            Id = id,
            Name = "Intended Test Job Test",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(GetData()),
            CreatedBy = Guid.NewGuid()
        };

        var data = JsonNode.Parse(job.Data).AsObject();

        var logExpectation = new Log
        {
            JobId = id,
            LogType = LogType.Success,
            Message = message
        };

        //Act
        await _uut.TestJob(job, data, CancellationToken.None);

        //Assert
        await JobHandlerRepositoryMock
            .Received(1)
            .LogToDb
            (
                ArgEx.IsEquivalentTo(logExpectation, opt => opt
                    .Excluding(x => x.LoggedAt),
                        _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task HandleJob_HttpPostJobSucceeds_ClientServiceCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        string url = "api/v1/some/service/url";

        var job = new Job
        {
            Id = id,
            Name = "Intended HttpPost Job Test",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(GetData()),
            CreatedBy = Guid.NewGuid()
        };

        var data = JsonNode.Parse(job.Data).AsObject();

        JobHandlerClientServiceMock.HttpPost(Arg.Any<HttpJob>(), CancellationToken.None)
            .Returns(Result.Success);

        //Act
        await _uut.HttpPostJob(job, data, null, CancellationToken.None);

        //Assert
        await JobHandlerClientServiceMock
            .Received(1)
            .HttpPost
            (
                ArgEx.IsEquivalentTo(new HttpJob { Url = url }, testOutputHelper: _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task HandleJob_HttpPostJobFails_LogToDbCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        string url = "api/v1/some/service/url";

        var job = new Job
        {
            Id = id,
            Name = "Failed HttpPost Job Test",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(GetData()),
            CreatedBy = Guid.NewGuid()
        };

        var data = JsonNode.Parse(job.Data).AsObject();

        var error = new Error("HttpPost", HttpStatusCode.InternalServerError, "Some Error Message", "Type of Error");
        var logExpectation = new Log
        {
            JobId = id,
            LogType = LogType.Failure,
            Message = error.Message
        };
        JobHandlerClientServiceMock.HttpPost(Arg.Any<HttpJob>(), CancellationToken.None)
            .Returns(Result.Failure(error));

        //Act
        await _uut.HttpPostJob(job, data, null, CancellationToken.None);

        //Assert
        await JobHandlerRepositoryMock
            .Received(1)
            .LogToDb
            (
                ArgEx.IsEquivalentTo(logExpectation, opt => opt
                    .Excluding(x => x.LoggedAt),
                        _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task HandleJob_HttpGetSucceeds_ClientServiceCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        string url = "api/v1/some/service/url";

        var job = new Job
        {
            Id = id,
            Name = "Intended HttpGet Job Test",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(GetData()),
            CreatedBy = Guid.NewGuid()
        };

        var data = JsonNode.Parse(job.Data).AsObject();

        string successMessage = "Success";
        var response = new HttpResponseMessage
        {
            Content = new StringContent(successMessage)
        };

        JobHandlerClientServiceMock.HttpGet(Arg.Any<HttpJob>(), CancellationToken.None)
            .Returns(Result<HttpResponseMessage>.Success(response));

        var logExpectation = new Log
        {
            JobId = id,
            LogType = LogType.Success,
            Message = successMessage
        };

        //Act
        await _uut.HttpGetJob(job, data, null, CancellationToken.None);

        //Assert
        await JobHandlerClientServiceMock
            .Received(1)
            .HttpGet
            (
                ArgEx.IsEquivalentTo(new HttpJob { Url = url }, testOutputHelper: _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
        await JobHandlerRepositoryMock
            .Received(1)
            .LogToDb
            (
                ArgEx.IsEquivalentTo(logExpectation, opt => opt
                    .Excluding(x => x.LoggedAt),
                        _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task HandleJob_HttpGetFails_LogToDbCalled()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        string url = "api/v1/some/service/url";

        var job = new Job
        {
            Id = id,
            Name = "Failed HttpGet Job Test",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(GetData()),
            CreatedBy = Guid.NewGuid()
        };

        var data = JsonNode.Parse(job.Data).AsObject();

        var error = new Error("HttpGet", HttpStatusCode.InternalServerError, "Some Error Message", "Type of Error");
        var logExpectation = new Log
        {
            JobId = id,
            LogType = LogType.Failure,
            Message = error.Message
        };
        JobHandlerClientServiceMock.HttpGet(Arg.Any<HttpJob>(), CancellationToken.None)
            .Returns(error);

        //Act
        await _uut.HttpGetJob(job, data, null, CancellationToken.None);

        //Assert
        await JobHandlerRepositoryMock
            .Received(1)
            .LogToDb
            (
                ArgEx.IsEquivalentTo(logExpectation, opt => opt
                    .Excluding(x => x.LoggedAt),
                        _testOutputHelper),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task CreateRetrySchedule_ValidJob_ScheduleCreated()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        var job = new Job
        {
            Id = id,
            Name = "Original Job",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(GetData()),
            CreatedBy = Guid.NewGuid()
        };
        SchedulesRepositoryMock.Create(Arg.Any<Job>(), CancellationToken.None)
            .Returns(Task.CompletedTask);

        var expectation = new Job
        {
            Name = "Retry - Original Job",
            Schedule = "0 0/15 * * * *",
            Data = JsonSerializer.Serialize(new
            {
                type = "retry",
                originalJobId = id
            }),
            Repeats = 5
        };

        //Act
        await _uut.CreateRetrySchedule(job, CancellationToken.None);

        //Assert
        await SchedulesRepositoryMock
            .Received(1)
            .Create(
                Arg.Is<Job>(j =>
                    j.Name == expectation.Name &&
                    j.Schedule == expectation.Schedule &&
                    j.Data == expectation.Data &&
                    j.Repeats == expectation.Repeats
                ),
                Arg.Any<CancellationToken>()
            );
    }

    private static JsonElement GetData()
    {
        var data = new
        {
            t = "test",
            message = "Test Message",
            url = "api/v1/some/service/url"
        };
        return JsonSerializer.SerializeToElement(data);
    }
}
