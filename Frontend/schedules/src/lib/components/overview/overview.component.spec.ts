import { FlowsAPIClientService, JobDTO, JobTypes, LogType, SchedulesAPIClientService } from "@affinity-it/api-clients";
import { AjourDialogService } from "@affinity-it/components-ng";
import "@affinity-it/tools-ts";
import { Router } from "@angular/router";
import { createComponentFactory, Spectator } from "@ngneat/spectator";
import { TranslateModule } from "@ngx-translate/core";
import { MockProvider } from "ng-mocks";
import { of } from "rxjs";
import { SchedulesDataSource } from "../../data-sources/schedules-data-source";
import { OverviewComponent } from "./overview.component";

describe("SchedulesOverviewComponent", () => {
  let spectator: Spectator<OverviewComponent>;

  const createComponent = createComponentFactory({
    component: OverviewComponent,
    providers: [
      MockProvider(SchedulesDataSource),
      MockProvider(SchedulesAPIClientService, {
        getSchedules: jasmine.createSpy("getSchedules").and.returnValue(of([])),
        deleteSchedule: jasmine.createSpy("deleteSchedule").and.returnValue(of(null))
      }),
      MockProvider(FlowsAPIClientService, {
        getFlowsByType: jasmine.createSpy("getFlowsByType").and.returnValue(of([]))
      }),
      MockProvider(AjourDialogService, {
        openConfirmDialog: jasmine.createSpy("openConfirmDialog")
      })
    ],
    declarations: [],
    imports: [TranslateModule.forRoot()]
  });

  beforeEach(() => {
    spectator = createComponent();
    const dataSource = spectator.inject(SchedulesDataSource);
    spyOn(dataSource, "loadEntries").and.returnValue();

    const apiClientService = spectator.inject(SchedulesAPIClientService);
    (apiClientService.getSchedules as jasmine.Spy).and.returnValue(of([]));
  });

  it("should create", () => {
    expect(spectator.component).toBeTruthy();
  });

  describe("CreateButton", () => {
    it("should navigate to the create schedule flow page", () => {
      const router = spectator.inject(Router);
      const navigateSpy = spyOn(router, "navigate");

      spectator.component.didClickCreateSchedule();

      expect(navigateSpy).toHaveBeenCalledWith([`/admin/flows/schedules/create`], {
        queryParams: { url: "/admin/schedules/overview" }
      });
    });
  });

  describe("Delete Button", () => {
    let dialogService: jasmine.SpyObj<AjourDialogService>;
    let apiClientService: jasmine.SpyObj<SchedulesAPIClientService>;
    const mockSchedule: JobDTO = {
      id: "1234",
      name: "Test Schedule",
      schedule: "0 0 * * *",
      data: {
        type: JobTypes.HttpPost,
        url: "http://some.test.service",
        timeout: "30",
        message: null,
        originalJobId: null
      },
      repeats: null,
      ttl: null,
      createdBy: "testUser",
      createdAt: new Date(),
      logStatus: LogType.Undeclared,
      lastExecutedAt: new Date()
    };

    beforeEach(() => {
      dialogService = spectator.inject(AjourDialogService);
      apiClientService = spectator.inject(SchedulesAPIClientService);

      dialogService.openConfirmDialog.and.returnValue(of(true));
    });

    it("should open confirmation box when delete button is clicked", () => {
      spectator.component.deleteSchedule(mockSchedule.id);

      expect(dialogService.openConfirmDialog).toHaveBeenCalled();
    });

    it("should call delete API when confirmed", () => {
      spectator.component.deleteSchedule(mockSchedule.id);

      expect(apiClientService.deleteSchedule).toHaveBeenCalledWith(mockSchedule.id);
    });
  });
});
