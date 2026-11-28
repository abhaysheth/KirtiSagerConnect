import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { DirectoryComponent } from './directory.component';
import { DirectoryFormComponent } from './directory-form.component';
import { DirectoryService } from './directory.service';

describe('Resident directories', () => {
  const row = {
    id: 'vendor-a',
    name: 'Test Repairs',
    category: 'appliance-repair',
    mobile: '+12025550107',
    count: 2,
  };
  const params = convertToParamMap({ id: row.id });
  it('renders call and WhatsApp links using the listing contact', async () => {
    TestBed.configureTestingModule({
      imports: [DirectoryComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { data: { kind: 'vendors', mode: 'detail' }, paramMap: params },
            paramMap: of(params),
          },
        },
        { provide: DirectoryService, useValue: { detail: () => of(row) } },
      ],
    });
    const fixture = TestBed.createComponent(DirectoryComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('a[href^="tel:"]').getAttribute('href')).toBe(
      'tel:' + row.mobile,
    );
    expect(
      fixture.nativeElement.querySelector('a[href^="https://wa.me/"]').getAttribute('href'),
    ).toBe('https://wa.me/' + row.mobile.slice(1));
  });
  it('requires a resident choice after a shared-number conflict', () => {
    const recommend = vi
      .fn()
      .mockReturnValue(
        throwError(() => ({ error: { message: 'Confirm provider', candidates: [row] } })),
      );
    TestBed.configureTestingModule({
      imports: [DirectoryFormComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { data: { kind: 'vendors' }, paramMap: convertToParamMap({}) } },
        },
        { provide: DirectoryService, useValue: { recommend } },
      ],
    });
    const fixture = TestBed.createComponent(DirectoryFormComponent);
    const component = fixture.componentInstance;
    component.save();
    expect(recommend).toHaveBeenCalledTimes(1);
    expect(component.candidates()).toEqual([row]);
    component.confirm(row);
    expect(recommend.mock.lastCall?.[1]).toBe(row.id);
    expect(component.form.name).toBe(row.name);
  });
});
