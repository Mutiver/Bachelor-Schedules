import "@affinity-it/tools-ts";

import {
  CreateJobDTO,
  JobDTO,
  JobHandlerAPIClientService,
  JobTypes,
  LogType,
  SchedulesAPIClientService
} from "@affinity-it/api-clients";
import { AjourDialogService } from "@affinity-it/components-ng";
import { UserAPIService } from "@affinity-it/core-ng";
import { MAT_DIALOG_DATA, MatDialogRef } from "@angular/material/dialog";
import { createComponentFactory, Spectator } from "@ngneat/spectator";
import { TranslateModule } from "@ngx-translate/core";
import { MockProvider } from "ng-mocks";
import { of } from "rxjs";
import { LogsDataSource } from "../../data-sources/logs-data-source";
import { DetailsComponent } from "./details.component";

describe("SchedulesDetailsComponent", () => {
  let spectator: Spectator<DetailsComponent>;

  let dto: JobDTO;

  const createComponent = createComponentFactory({
    component: DetailsComponent,
    providers: [
      MockProvider(LogsDataSource),
      MockProvider(SchedulesAPIClientService, {
        getSchedule: jasmine.createSpy("getSchedule").and.returnValue(of()),
        updateSchedule: jasmine.createSpy("updateSchedule").and.returnValue(of()),
        deleteSchedule: jasmine.createSpy("deleteSchedule").and.returnValue(of())
      }),
      MockProvider(JobHandlerAPIClientService, {
        manualJobExecution: jasmine.createSpy("manualJobExecution").and.returnValue(of())
      }),
      MockProvider(AjourDialogService, {
        openConfirmDialog: jasmine.createSpy("openConfirmDialog").and.returnValue(of(true))
      }),
      MockProvider(UserAPIService),
      { provide: MatDialogRef, useValue: { close: jasmine.createSpy("close") } },
      {
        provide: MAT_DIALOG_DATA,
        useValue: {
          scheduleId: "1234"
        }
      }
    ],
    declarations: [],
    imports: [TranslateModule.forRoot()]
  });

  beforeEach(() => {
    spectator = createComponent();
    dto = {
      id: "1234",
      name: "Test Schedule",
      schedule: "0 0 * * * *",
      data: {
        type: JobTypes.HttpPost,
        url: "http://some.test.service",
        timeout: "30",
        message: null,
        originalJobId: null
      },
      repeats: 1,
      ttl: null,
      logStatus: LogType.Success,
      createdAt: new Date(),
      createdBy: "12345",
      lastExecutedAt: null
    };
    spectator.component.schedule = dto;

    const dataSource = spectator.inject(LogsDataSource);
    spyOn(dataSource, "loadEntries").and.returnValue();
  });

  it("should create", () => {
    expect(spectator.component).toBeTruthy();
  });

  describe("Save Button", () => {
    let apiSchedulesClientService: jasmine.SpyObj<SchedulesAPIClientService>;

    beforeEach(() => {
      apiSchedulesClientService = spectator.inject(SchedulesAPIClientService);
    });

    it("should save changes to schedule", () => {
      spectator.component.toggleEdit("schedule");
      spectator.component.editForm.controls["schedule"].setValue("@midnight");
      let expectedDto: CreateJobDTO = {
        name: dto.name,
        schedule: "@midnight",
        data: dto.data,
        repeats: dto.repeats,
        ttl: dto.ttl
      };

      spectator.component.save();

      expect(apiSchedulesClientService.updateSchedule).toHaveBeenCalledWith("1234", expectedDto);
    });
  });

  describe("Cancel Button", () => {
    it("should close all edit fields without saving", () => {
      spectator.component.toggleEdit("schedule");

      spectator.component.cancel();

      expect(spectator.component.editingAny).toBeFalse();
    });
  });

  describe("Run Button", () => {
    let apiJobHandlerClientService: jasmine.SpyObj<JobHandlerAPIClientService>;

    beforeEach(() => {
      apiJobHandlerClientService = spectator.inject(JobHandlerAPIClientService);
    });

    it("should run job immediately", () => {
      spectator.component.executeJob();

      expect(apiJobHandlerClientService.manualJobExecution).toHaveBeenCalledWith(dto.id);
    });
  });

  describe("Delete Button", () => {
    let dialogService: jasmine.SpyObj<AjourDialogService>;
    let apiSchedulesClientService: jasmine.SpyObj<SchedulesAPIClientService>;

    beforeEach(() => {
      dialogService = spectator.inject(AjourDialogService);
      apiSchedulesClientService = spectator.inject(SchedulesAPIClientService);
    });

    it("should open confirmation box when delete button is clicked", () => {
      spectator.component.deleteSchedule();

      expect(dialogService.openConfirmDialog).toHaveBeenCalled();
    });

    it("should call delete API when confirmed", () => {
      spectator.component.deleteSchedule();

      expect(apiSchedulesClientService.deleteSchedule).toHaveBeenCalledWith(dto.id);
    });
  });
});
