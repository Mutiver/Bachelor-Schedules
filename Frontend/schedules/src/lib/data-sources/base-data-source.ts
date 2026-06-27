import { PagedResponseDTO } from "@affinity-it/core-ng";
import { DataSource } from "@angular/cdk/collections";
import { signal } from "@angular/core";
import { BehaviorSubject, Observable } from "rxjs";

export abstract class BaseDataSource<T> implements DataSource<T> {
	protected latestPage: PagedResponseDTO<T> | undefined;
	protected entries$ = new BehaviorSubject<T[]>([]);

	public $loading = signal(false);

	public get totalAmountOfEntries(): number {
		return this.latestPage?.total ?? 0;
	}

	protected set loading(loading: boolean) {
		this.$loading.set(loading);
	}

	public connect(): Observable<readonly T[]> {
		return this.entries$.asObservable();
	}

	public disconnect(): void {
		this.entries$.complete();
		this.entries$.unsubscribe();
	}
}
