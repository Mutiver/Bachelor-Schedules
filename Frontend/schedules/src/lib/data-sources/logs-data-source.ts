import { LogDTO, SchedulesAPIClientService } from "@affinity-it/api-clients";
import { DestroyRef, inject, Injectable } from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { BaseDataSource } from "./base-data-source";

@Injectable({
  providedIn: "root"
})
export class LogsDataSource extends BaseDataSource<LogDTO> {
  private readonly schedulesAPIClientService = inject(SchedulesAPIClientService);
  private readonly destroyRef = inject(DestroyRef);

  public jobId: string;

  public loadEntries(page: number, pageSize: number, searchQuery: string | null): void {
    this.loading = true;
    this.schedulesAPIClientService
      .getLogsByJobId(this.jobId, page, pageSize, searchQuery)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((data) => {
        this.loading = false;
        this.entries$.next(data.data);
        this.latestPage = data;
      });
  }

  public override disconnect(): void {
    // Empty to avoid errors on unsubscribe
  }
}