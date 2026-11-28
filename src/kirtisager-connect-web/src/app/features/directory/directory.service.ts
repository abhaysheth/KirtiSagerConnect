import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

export type Kind = 'businesses' | 'vendors';
export interface Entry {
  listingType?: string;
  jobTitle?: string;
  companyName?: string;
  jobProfession?: string;
  address?: string;
  id: string;
  name: string;
  category: string;
  mobile: string;
  description?: string;
  active?: boolean;
  count?: number;
}
export interface Candidate {
  id: string;
  name: string;
  category: string;
}
export interface PersonalRecommendation {
  id: string;
  note: string;
  vendor: Entry;
}
export const categories = {
  businesses: ['food', 'retail', 'professional-services', 'home-services', 'other'],
  vendors: ['plumbing', 'electrical', 'cleaning', 'appliance-repair', 'other'],
};
export interface Input {
  listingType?: string;
  jobTitle?: string;
  companyName?: string;
  jobProfession?: string;
  address?: string;
  name: string;
  category: string;
  mobile: string;
  description: string;
  note: string;
}
@Injectable({ providedIn: 'root' })
export class DirectoryService {
  private http = inject(HttpClient);
  private base = environment.apiBaseUrl;
  list(kind: Kind, q: string, category: string, page: number) {
    return this.http.get<Entry[]>(this.base + '/' + kind, { params: { q, category, page } });
  }
  detail(kind: Kind, id: string) {
    return this.http.get<Entry>(this.base + '/' + kind + '/' + id);
  }
  myBusinesses() {
    return this.http.get<Entry[]>(this.base + '/me/businesses');
  }
  myRecommendations() {
    return this.http.get<PersonalRecommendation[]>(this.base + '/me/vendor-recommendations');
  }
  saveBusiness(form: Input, id?: string) {
    const { name, category, mobile, description } = form;
    const { listingType, jobTitle, companyName, jobProfession, address } = form;
    const body = { name, category, mobile, description, listingType, jobTitle, companyName, jobProfession, address };
    return id
      ? this.http.patch<Entry>(this.base + '/businesses/' + id, body)
      : this.http.post<Entry>(this.base + '/businesses', body);
  }
  deactivate(id: string) {
    return this.http.patch<Entry>(this.base + '/businesses/' + id, { active: false });
  }
  recommend(form: Input, vendorId?: string, distinct = false) {
    const { name, category, mobile, note } = form;
    return this.http.post<{ vendorId: string }>(this.base + '/vendor-recommendations', {
      name,
      category,
      mobile,
      note,
      vendorId,
      distinct,
    });
  }
}
