import {
  CreateJobDTO,
  JobDTO,
  JobHandlerAPIClientService,
  JobTypes,
  SchedulesAPIClientService
} from "@affinity-it/api-clients";
import { AjourDialogService } from "@affinity-it/components-ng";
import { UserAPIService } from "@affinity-it/core-ng";
import { CommonModule } from "@angular/common";
import { Component, DestroyRef, effect, Inject, inject, OnInit, Signal, ViewChild } from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from "@angular/forms";
import { MatButtonModule } from "@angular/material/button";
import { MAT_DIALOG_DATA, MatDialogRef } from "@angular/material/dialog";
import { MatFormField, MatLabel } from "@angular/material/form-field";
import { MatIcon } from "@angular/material/icon";
import { MatInput } from "@angular/material/input";
import { MatPaginator } from "@angular/material/paginator";
import { MatSnackBar } from "@angular/material/snack-bar";
import { MatTableModule } from "@angular/material/table";
import { TranslatePipe, TranslateService } from "@ngx-translate/core";
import { filter, switchMap, tap } from "rxjs";
import { LogsDataSource } from "../../data-sources/logs-data-source";

@Component({
  selector: "lib-details",
  imports: [
    CommonModule,
    MatIcon,
    MatButtonModule,
    ReactiveFormsModule,
    MatLabel,
    MatFormField,
    MatInput,
    MatPaginator,
    MatTableModule,
    TranslatePipe
  ],
  templateUrl: "./details.component.html",
  styleUrl: "./details.component.scss"
})
export class DetailsComponent implements OnInit {
  public schedule: JobDTO | null = null;
  public scheduleId: string;
  public createdByUserName: string | null = null;

  public dataOrder: (keyof JobDTO["data"])[] = ["type", "message", "url", "timeout", "originalJobId"];
  public visibleDataFields: (keyof JobDTO["data"])[];

  public editForm = new FormGroup({});

  public editing = [];
  public editingAny: boolean;

  public seeLogs: boolean = false;

  private readonly logsDataSource = inject(LogsDataSource);
  private readonly schedulesAPIClientService = inject(SchedulesAPIClientService);
  private readonly jobHandlerAPIClientService = inject(JobHandlerAPIClientService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackBar = inject(MatSnackBar);
  private readonly dialogService = inject(AjourDialogService);
  private readonly translateService = inject(TranslateService);
  private readonly dialogRef = inject(MatDialogRef<DetailsComponent>);
  private readonly userAPIService = inject(UserAPIService);

  public get dataSource(): LogsDataSource {
    return this.logsDataSource;
  }

  public get columns(): string[] {
    return ["logType", "message", "loggedAt"];
  }

  public get isLoading$(): Signal<boolean> {
    return this.dataSource.$loading;
  }

  private paginator: MatPaginator;
  @ViewChild(MatPaginator, { static: false }) public set matPaginator(paginator: MatPaginator) {
    if (!this.paginator) {
      this.paginator = paginator;
    }
    this.setPagination();
  }

  constructor(@Inject(MAT_DIALOG_DATA) public data: { scheduleId: string }) {
    this.scheduleId = data.scheduleId;
    this.logsDataSource.jobId = this.scheduleId;

    effect(
        () => {
          if (this.paginator) {
            this.logsDataSource.loadEntries(this.paginator.pageIndex + 1, this.paginator.pageSize, null);
          } else {
            this.logsDataSource.loadEntries(1, 5, null);
        }
        }
      );
  }

  private setPagination(): void {
    if (this.paginator) {
      this.paginator.page
        .pipe(
          takeUntilDestroyed(this.destroyRef),
          tap(() => {
            this.logsDataSource.loadEntries(this.paginator.pageIndex + 1, this.paginator.pageSize, null);
          })
        )
        .subscribe();
    }
  }

  public ngOnInit(): void {
    this.schedulesAPIClientService
      .getSchedule(this.scheduleId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((data) => {
        this.schedule = data;
        this.schedule.data.type = Object.values(data.data)[0] as JobTypes;
        this.visibleDataFields = this.dataOrder.filter(
          (key) =>
            this.schedule.data[key] !== undefined && this.schedule.data[key] !== null && this.schedule.data[key] !== ""
        );
        if (data.createdBy) {
          this.userAPIService
            .getUserById(data.createdBy)
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe((user) => {
              this.createdByUserName = [user.firstName, user.middleName, user.lastName].filter(Boolean).join(" ");
            });
        }
      });
  }

  public viewLogs(): void {
    this.seeLogs = !this.seeLogs;
  }

  public executeJob(): void {
    this.dialogService
      .openConfirmDialog(
        "schedules.execute.title",
        "schedules.execute.confirmation",
        "schedules.execute.displayName",
        "general.cancel"
      )
      .pipe(
        filter((shouldExecute) => shouldExecute),
        switchMap(() => this.jobHandlerAPIClientService.manualJobExecution(this.scheduleId)),
        tap({
          next: () => {
            this.showSnackbar("schedules.execute.success");
            this.dialogRef.close();
          },
          error: () => {
            this.showSnackbar("schedules.execute.error");
          }
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe();  
  }

  public deleteSchedule(): void {
    this.dialogService
      .openConfirmDialog(
        "schedules.delete.title",
        "schedules.delete.confirmation",
        "schedules.delete.displayName",
        "general.cancel"
      )
      .pipe(
        filter((shouldDelete) => shouldDelete),
        switchMap(() => this.schedulesAPIClientService.deleteSchedule(this.scheduleId)),
        tap({
          next: () => {
            this.showSnackbar("schedules.delete.success");
            this.dialogRef.close();
          },
          error: () => {
            this.showSnackbar("schedules.delete.error");
          }
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe();
  }

  private showSnackbar(messageKey: string): void {
    this.snackBar.open(this.translateService.instant(messageKey), undefined, { duration: 6000 });
  }

  public toggleEdit(field: string): void {
    if (this.editing[field] === false || this.editing[field] === undefined) {
      this.editForm.addControl(field, new FormControl("", { validators: [Validators.required] }));
      this.editing[field] = true;
    } else {
      this.editForm.removeControl(field);
      this.editing[field] = false;
    }

    this.editingAny = Object.values(this.editing).some((value) => value === true);
  }

  public cancel(): void {
    Object.keys(this.editing).forEach((key) => {
      this.editing[key] = false;
    });
    this.editingAny = false;
    this.editForm.reset();
  }

  public save(): void {
    if (this.editForm.invalid) {
      return;
    }
    const scheduleData: CreateJobDTO = this.mapFormDTO();
    this.schedulesAPIClientService
      .updateSchedule(this.scheduleId, scheduleData)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(
            this.translateService.instant("schedules.update.success"),
            this.translateService.instant("schedules.update.close"),
            { duration: 2000 }
          );
          this.dialogRef.close();
        }
      });
  }

  private mapFormDTO(): CreateJobDTO {
    const formValue = this.editForm.getRawValue();
    return {
      name: this.schedule?.name,
      schedule: formValue["schedule"] || this.schedule.schedule,
      data: {
        type: this.schedule.data.type,
        message: formValue["message"] || this.schedule.data.message,
        url: formValue["url"] || this.schedule.data.url,
        timeout: formValue["timeout"] || this.schedule.data.timeout,
        originalJobId: formValue["originalJobId"] || this.schedule.data.originalJobId
      },
      repeats: formValue["repeats"] || this.schedule.repeats,
      ttl: formValue["ttl"] || this.schedule.ttl
    };
  }
}
