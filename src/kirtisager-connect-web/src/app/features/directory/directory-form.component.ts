import { Component, inject, signal, OnInit } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { Candidate, categories, DirectoryService, Input, Kind } from './directory.service';

@Component({
  standalone: true,
  imports: [FormsModule, RouterLink, MatButtonModule],
  styleUrl: './directory.scss',
  template: ` <main class="directory">
    <a [routerLink]="['/', kind]">Back to directory</a>
    <h1>{{ business ? (id ? 'Edit profession' : 'Add profession') : 'Recommend a vendor' }}</h1>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    @if (ready()) {
      <form #entry="ngForm" (ngSubmit)="entry.valid && save()" (input)="candidates.set([])">
        @if (business) {
          <label>Profession type<select required name="listingType" [(ngModel)]="form.listingType">
            <option>Business</option><option>Job</option><option>Other</option>
          </select></label>
        }
        @if (business && form.listingType === 'Job') {
          <label>Job title<input required maxlength="120" name="jobTitle" [(ngModel)]="form.jobTitle"></label>
          <label>Company name<input required maxlength="120" name="companyName" [(ngModel)]="form.companyName"></label>
          <label>Profession<select required name="jobProfession" [(ngModel)]="form.jobProfession">
            <option value="">Choose your profession</option>
            @for (profession of jobProfessions; track profession) {<option>{{profession}}</option>}
          </select></label>
        } @else {
        <label
          >{{ business ? (form.listingType === 'Other' ? 'Profession title' : 'Business name') : 'Provider name'
          }}<input required maxlength="120" name="name" [(ngModel)]="form.name"
        /></label>
        <label
          >Category<select
            required
            name="category"
            [(ngModel)]="form.category"
            (change)="candidates.set([])"
          >
            <option value="">Choose a category</option>
            @for (c of options; track c) {
              <option [value]="c">{{ c.replaceAll('-', ' ') }}</option>
            }
          </select></label
        >
        }
        <label
          >Public contact mobile<input
            required
            type="tel"
            maxlength="25"
            name="mobile"
            [(ngModel)]="form.mobile"
        /></label>
        <p class="field-hint">This contact number is visible to signed-in residents.</p>
        @if (business && form.listingType === 'Business') {
          <label>Address (optional)<input maxlength="240" name="address" [(ngModel)]="form.address"></label>
        }
        @if (business) {
          <label
            >Description (optional)<textarea
              maxlength="1000"
              name="description"
              [(ngModel)]="form.description"
            ></textarea>
          </label>
        } @else {
          <label
            >Private recommendation note (optional)<textarea
              maxlength="500"
              name="note"
              [(ngModel)]="form.note"
            ></textarea>
          </label>
        }
        @if (candidates().length) {
          <h2>Who uses this number?</h2>
          <p>Select the provider you mean, or confirm that your entry is a different provider.</p>
          @for (c of candidates(); track c.id) {
            <button type="button" mat-button [disabled]="busy()" (click)="confirm(c)">
              {{ c.name }} · {{ c.category }}
            </button>
          }
          <button
            type="button"
            mat-button
            [disabled]="busy() || entry.invalid"
            (click)="save(undefined, true)"
          >
            Different provider with this number
          </button>
        } @else {
          <button mat-flat-button [disabled]="busy() || entry.invalid">
            {{ busy() ? 'Saving…' : id ? 'Save changes' : business ? '+ Add profession' : '+ Recommend vendor' }}
          </button>
        }
      </form>
    }
  </main>`,
})
export class DirectoryFormComponent implements OnInit {
  private api = inject(DirectoryService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  kind: Kind = this.route.snapshot.data['kind'];
  business = this.kind === 'businesses';
  options = categories[this.kind];
  id = this.route.snapshot.paramMap.get('id') ?? undefined;
  jobProfessions = ['IT', 'Advocate', 'Doctor', 'Mechanic', 'Teacher', 'Engineer', 'Finance', 'Other'];
  form: Input = { listingType: 'Business', jobTitle: '', companyName: '', jobProfession: '', address: '', name: '', category: '', mobile: '', description: '', note: '' };
  ready = signal(!this.id);
  busy = signal(false);
  error = signal('');
  candidates = signal<Candidate[]>([]);
  ngOnInit() {
    if (this.id)
      this.api.detail(this.kind, this.id).subscribe({
        next: (row) => {
          this.form = {
            listingType: row.listingType || 'Business',
            jobTitle: row.jobTitle || '',
            companyName: row.companyName || '',
            jobProfession: row.jobProfession || '',
            address: row.address || '',
            name: row.name,
            category: row.category,
            mobile: row.mobile,
            description: row.description || '',
            note: '',
          };
          this.ready.set(true);
        },
        error: () => this.error.set('Could not load this listing.'),
      });
  }
  confirm(c: Candidate) {
    this.form.name = c.name;
    this.form.category = c.category;
    this.save(c.id);
  }
  save(vendorId?: string, distinct = false) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    const failed = (e: { error?: { message?: string; candidates?: Candidate[] } }) => {
      this.busy.set(false);
      this.error.set(e.error?.message || 'Could not save. Please try again.');
      this.candidates.set(e.error?.candidates || []);
    };
    if (this.business)
      this.api
        .saveBusiness(this.form, this.id)
        .subscribe({ next: (r) => this.router.navigate(['/businesses', r.id]), error: failed });
    else
      this.api
        .recommend(this.form, vendorId, distinct)
        .subscribe({ next: (r) => this.router.navigate(['/vendors', r.vendorId]), error: failed });
  }
}
