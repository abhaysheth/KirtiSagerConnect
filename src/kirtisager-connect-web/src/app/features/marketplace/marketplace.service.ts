import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';

export type ListingType = 'ForSale' | 'GiveAway' | 'LookingToBuy' | 'Exchange';
export type Status = 'Active' | 'Reserved' | 'Completed' | 'Expired' | 'Archived';
export type Condition = 'New' | 'LikeNew' | 'Good' | 'Fair';
export const types: {value: ListingType; label: string}[] = [
  {value:'ForSale',label:'Sell an Item'}, {value:'GiveAway',label:'Give Away'},
  {value:'LookingToBuy',label:'Looking to Buy'}, {value:'Exchange',label:'Exchange'}
];
export const conditions: {value:Condition;label:string}[] = [
  {value:'New',label:'New'},{value:'LikeNew',label:'Like New'},{value:'Good',label:'Good'},{value:'Fair',label:'Fair'}
];
export interface Category { id:string; name:string; }
export interface Photo { id:string; displayOrder:number; url:string; }
export interface ListingInput {
  listingType:ListingType; categoryId:string; title:string; description:string; price:number|null;
  isNegotiable:boolean; itemCondition:Condition|null; expectedExchangeItem:string|null;
  contactNumber:string; whatsAppNumber:string|null; contactPreference:'Call'|'WhatsApp'|'Both'; version?:string;
}
export interface Listing extends ListingInput {
  id:string; category:string; status:Status; publishedAt:string; expiresAt:string; completedAt:string|null;
  ownerName:string; isOwner:boolean; version:string; images:Photo[];
}
export interface ListingPage {items:Listing[];total:number;page:number;pageSize:number;}
export function typeLabel(type:ListingType) {return types.find(t=>t.value===type)?.label ?? type;}
export function completionLabel(type:ListingType) {return {ForSale:'Sold',GiveAway:'Donated',LookingToBuy:'Found',Exchange:'Exchanged'}[type];}
export function priceLabel(item:ListingInput) {
  if(item.listingType==='GiveAway') return 'Free';
  const amount=item.price==null?'':new Intl.NumberFormat('en-IN',{style:'currency',currency:'INR',maximumFractionDigits:2}).format(item.price);
  if(item.listingType==='LookingToBuy') return amount ? 'Budget '+amount : 'Budget flexible';
  if(item.listingType==='Exchange') return amount ? 'Exchange · '+amount : 'Exchange';
  return amount;
}
@Injectable({providedIn:'root'})
export class MarketplaceService {
  private http=inject(HttpClient);
  private root=environment.apiBaseUrl+'/marketplace';
  categories() {return this.http.get<Category[]>(this.root+'/categories');}
  browse(filters:Record<string,string|number>,mine=false) {
    let params=new HttpParams();
    for(const [key,value] of Object.entries(filters)) if(value!=='' && value!=null) params=params.set(key,value);
    return this.http.get<ListingPage>(this.root+'/listings'+(mine?'/mine':''),{params});
  }
  detail(id:string) {return this.http.get<Listing>(this.root+'/listings/'+id);}
  save(input:ListingInput,id?:string) {return id?this.http.put<Listing>(this.root+'/listings/'+id,input):this.http.post<Listing>(this.root+'/listings',input);}
  status(item:Listing,status:Status) {return this.http.patch<Listing>(this.root+'/listings/'+item.id+'/status',{status,version:item.version});}
  renew(item:Listing) {return this.http.post<Listing>(this.root+'/listings/'+item.id+'/renew',{version:item.version});}
  upload(item:Listing,file:File) {const data=new FormData();data.append('file',file);data.append('version',item.version);return this.http.post<Listing>(this.root+'/listings/'+item.id+'/images',data);}
  remove(item:Listing,id:string) {return this.http.delete<Listing>(this.root+'/listings/'+item.id+'/images/'+id,{params:{version:item.version}});}
  reorder(item:Listing,ids:string[]) {return this.http.put<Listing>(this.root+'/listings/'+item.id+'/images/order',{imageIds:ids,version:item.version});}
}
