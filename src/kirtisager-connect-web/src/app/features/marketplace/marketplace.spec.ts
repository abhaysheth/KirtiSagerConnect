import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError, Subject } from 'rxjs';
import { MarketplaceFormComponent } from './marketplace-form.component';
import { MarketplaceComponent } from './marketplace.component';
import { MarketplaceCardComponent } from './marketplace-card.component';
import { MarketplaceService, Listing, priceLabel } from './marketplace.service';
import { AuthService } from '../../core/services/auth.service';

const row:Listing={id:'one',categoryId:'cat',category:'Furniture',listingType:'ForSale',title:'Study desk',description:'Wooden study desk',price:500,isNegotiable:true,itemCondition:'Good',expectedExchangeItem:null,contactNumber:'+12025550130',whatsAppNumber:'+12025550130',contactPreference:'Both',status:'Active',publishedAt:new Date().toISOString(),expiresAt:new Date().toISOString(),completedAt:null,ownerName:'Test Resident',isOwner:true,version:'v1',images:[]};
function setupForm(api:Partial<MarketplaceService>={}){
 TestBed.configureTestingModule({imports:[MarketplaceFormComponent],providers:[provideRouter([]),
 {provide:ActivatedRoute,useValue:{snapshot:{paramMap:convertToParamMap({})}}},
 {provide:AuthService,useValue:{currentUser:{mobileNumber:'+12025550130'}}},
 {provide:MarketplaceService,useValue:{categories:()=>of([{id:'cat',name:'Furniture'}]),...api}}]});
 return TestBed.createComponent(MarketplaceFormComponent);
}
describe('Marketplace form',()=>{
 it('clears irrelevant values and validates each type',async()=>{
  const f=setupForm();f.detectChanges();await f.whenStable();const c=f.componentInstance;
  c.input={...c.input,categoryId:'cat',title:'Desk',description:'A useful desk',price:500,itemCondition:'Good',isNegotiable:true,expectedExchangeItem:'Books'};
  c.changeType('GiveAway');expect(c.input.price).toBe(0);expect(c.input.isNegotiable).toBe(false);expect(c.input.expectedExchangeItem).toBe(null);
  expect(c.validation()).toContain('condition');c.input.itemCondition='Good';expect(c.validation()).toBe('');
  c.changeType('LookingToBuy');expect(c.validation()).toBe('');
  c.changeType('Exchange');c.input.itemCondition='Good';expect(c.validation()).toContain('exchange');
  c.changeType('ForSale');expect(c.validation()).toContain('price');
 });
 it('previews, reorders and removes selected images and rejects HEIC',()=>{
  const f=setupForm();const c=f.componentInstance;
  const create=vi.spyOn(URL,'createObjectURL').mockReturnValueOnce('blob:1').mockReturnValueOnce('blob:2');
  const revoke=vi.spyOn(URL,'revokeObjectURL').mockImplementation(()=>{});
  c.select({target:{files:[new File(['a'],'a.png',{type:'image/png'}),new File(['b'],'b.jpg',{type:'image/jpeg'})],value:''}} as unknown as Event);
  expect(create).toHaveBeenCalledTimes(2);c.moveSelection(1);expect(c.selections()[0].url).toBe('blob:2');
  c.removeSelection(0);expect(revoke).toHaveBeenCalledWith('blob:2');
  c.select({target:{files:[new File(['a'],'a.heic',{type:'image/heic'})],value:''}} as unknown as Event);
  expect(c.error()).toContain('HEIC');f.destroy();expect(revoke).toHaveBeenCalledWith('blob:1');
 });
 it('retains the published listing and remaining photo on upload failure',async()=>{
  const save=vi.fn().mockReturnValue(of(row));const upload=vi.fn().mockReturnValue(throwError(()=>({error:{message:'Upload failed'}})));
  const f=setupForm({save,upload});const c=f.componentInstance;c.input={...row};
  c.selections.set([{file:new File(['x'],'x.png',{type:'image/png'}),url:'blob:x'}]);
  await c.save();expect(c.listing()?.id).toBe('one');expect(c.selections()).toHaveLength(1);expect(c.error()).toContain('saved');
  await c.save();expect(save.mock.lastCall?.[1]).toBe('one');
 });
});
describe('Marketplace directory',()=>{
 it('renders the card price, condition, reserved indicator and title safely',()=>{
  TestBed.configureTestingModule({imports:[MarketplaceCardComponent],providers:[provideRouter([])]});
  const f=TestBed.createComponent(MarketplaceCardComponent);f.componentRef.setInput('item',{...row,title:'<script>bad</script>',status:'Reserved'});f.detectChanges();
  expect(f.nativeElement.textContent).toContain('Reserved');expect(f.nativeElement.textContent).toContain('Good');
  expect(f.nativeElement.querySelector('script')).toBe(null);expect(f.nativeElement.textContent).toContain('₹500');
  expect(priceLabel({...row,listingType:'GiveAway'})).toBe('Free');
 });
 it('shows loading and error states and retries',()=>{
  const pending=new Subject<any>();const browse=vi.fn().mockReturnValue(pending);
  TestBed.configureTestingModule({imports:[MarketplaceComponent],providers:[provideRouter([]),
   {provide:ActivatedRoute,useValue:{snapshot:{data:{mode:'list'},paramMap:convertToParamMap({})},paramMap:of(convertToParamMap({}))}},
   {provide:MarketplaceService,useValue:{categories:()=>of([]),browse}}]});
  const f=TestBed.createComponent(MarketplaceComponent);f.detectChanges();expect(f.nativeElement.textContent).toContain('Loading Marketplace');
  pending.error({error:{message:'Try again'}});f.detectChanges();expect(f.nativeElement.textContent).toContain('Try again');
  browse.mockReturnValue(of({items:[],total:0,page:1,pageSize:12}));f.componentInstance.load();f.detectChanges();expect(f.nativeElement.textContent).toContain('No listings found');
 });
 it('confirms owner status changes before sending the current version',()=>{
  const status=vi.fn().mockReturnValue(of({...row,status:'Reserved'}));const confirm=vi.spyOn(window,'confirm').mockReturnValue(false);
  TestBed.configureTestingModule({imports:[MarketplaceComponent],providers:[provideRouter([]),
   {provide:ActivatedRoute,useValue:{snapshot:{data:{mode:'detail'},paramMap:convertToParamMap({id:'one'})},paramMap:of(convertToParamMap({id:'one'}))}},
   {provide:MarketplaceService,useValue:{categories:()=>of([]),detail:()=>of(row),status}}]});
  const f=TestBed.createComponent(MarketplaceComponent);f.detectChanges();const c=f.componentInstance;
  c.change(row,'Reserved');expect(status).not.toHaveBeenCalled();confirm.mockReturnValue(true);c.change(row,'Reserved');
  expect(status).toHaveBeenCalledWith(row,'Reserved');expect(c.item()?.status).toBe('Reserved');
 });
});
