import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { of, Subject, throwError } from 'rxjs';

import { AccountService } from '../../services';
import { ListComponent } from './list.component';

type UserRow = { id: string; loginName: string; displayName: string; dateOfBirth: string; isDeleting?: boolean };

describe('ListComponent', () => {
    let component: ListComponent;
    let fixture: ComponentFixture<ListComponent>;
    const accountServiceSpy = jasmine.createSpyObj('AccountService', ['getAll', 'delete']);

    const sampleUsers: UserRow[] = [
        { id: '1', loginName: 'jdoe', displayName: 'Jane Doe', dateOfBirth: '1990-05-15T00:00:00' },
        { id: '2', loginName: 'asmith', displayName: 'Alice Smith', dateOfBirth: '1985-01-01T00:00:00' }
    ];

    beforeEach(async () => {
        accountServiceSpy.getAll.calls.reset();
        accountServiceSpy.delete.calls.reset();
        spyOn(window, 'confirm').and.returnValue(true);

        await TestBed.configureTestingModule({
            imports: [RouterTestingModule],
            declarations: [ListComponent],
            providers: [
                { provide: AccountService, useValue: accountServiceSpy }
            ]
        }).compileComponents();

        fixture = TestBed.createComponent(ListComponent);
        component = fixture.componentInstance;
    });

    it('loads users on init', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        fixture.detectChanges();

        expect(accountServiceSpy.getAll).toHaveBeenCalled();
        expect(component.users).toEqual(sampleUsers as typeof component.users);
    });

    it('sets aria-label on the Add User link', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        fixture.detectChanges();

        const addLink = (fixture.nativeElement as HTMLElement).querySelector('.btn-add-user');
        expect(addLink?.getAttribute('aria-label')).toBe('Add new user');
    });

    it('sets type="button" on delete buttons so they do not submit forms', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        fixture.detectChanges();

        const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('.btn-delete-user');
        expect(buttons.length).toBe(2);
        buttons.forEach(button => expect(button.getAttribute('type')).toBe('button'));
    });

    it('sets aria-label on delete buttons from rowLabel', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        fixture.detectChanges();

        const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('.btn-delete-user');
        expect(buttons.length).toBe(2);
        expect(buttons[0].getAttribute('aria-label')).toBe('Delete Jane Doe');
        expect(buttons[1].getAttribute('aria-label')).toBe('Delete Alice Smith');
    });

    it('sets aria-label on edit links from rowLabel', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        fixture.detectChanges();

        const links = (fixture.nativeElement as HTMLElement).querySelectorAll('.btn-edit-user');
        expect(links.length).toBe(2);
        expect(links[0].getAttribute('aria-label')).toBe('Edit Jane Doe');
        expect(links[1].getAttribute('aria-label')).toBe('Edit Alice Smith');
    });

    it('falls back to loginName on edit and delete aria-labels when displayName is missing', () => {
        const users = [{ id: '1', loginName: 'jdoe', displayName: '', dateOfBirth: '' }];
        accountServiceSpy.getAll.and.returnValue(of(users));

        fixture.detectChanges();

        const compiled = fixture.nativeElement as HTMLElement;
        expect(compiled.querySelector('.btn-edit-user')?.getAttribute('aria-label')).toBe('Edit jdoe');
        expect(compiled.querySelector('.btn-delete-user')?.getAttribute('aria-label')).toBe('Delete jdoe');
    });

    it('sets users to an empty array when getAll fails', () => {
        accountServiceSpy.getAll.and.returnValue(throwError(() => new Error('Server error')));

        fixture.detectChanges();

        expect(component.users).toEqual([]);
    });

    it('shows an empty-state message when the user list is empty', () => {
        accountServiceSpy.getAll.and.returnValue(of([]));

        fixture.detectChanges();

        const compiled = fixture.nativeElement as HTMLElement;
        expect(compiled.textContent).toContain('No users yet');
        const emptyCell = compiled.querySelector('[role="status"][aria-label="No users yet"]');
        expect(emptyCell).toBeTruthy();
        expect(emptyCell?.getAttribute('aria-live')).toBe('polite');
    });

    it('shows a loading spinner with status semantics while users are loading', () => {
        const getAllSubject = new Subject<UserRow[]>();
        accountServiceSpy.getAll.and.returnValue(getAllSubject.asObservable());

        fixture.detectChanges();

        const compiled = fixture.nativeElement as HTMLElement;
        const loadingCell = compiled.querySelector('[role="status"]');
        expect(component.users).toBeNull();
        expect(compiled.querySelector('.spinner-border-lg')).toBeTruthy();
        expect(loadingCell?.getAttribute('aria-label')).toBe('Loading users');
        expect(loadingCell?.getAttribute('aria-live')).toBe('polite');
        expect(compiled.querySelector('table')?.getAttribute('aria-busy')).toBe('true');

        getAllSubject.next(sampleUsers);
        getAllSubject.complete();
        fixture.detectChanges();

        expect(compiled.querySelector('.spinner-border-lg')).toBeFalsy();
        expect(compiled.querySelector('table')?.hasAttribute('aria-busy')).toBe(false);
        expect(component.users.length).toBe(2);
    });

    it('exposes table caption and column scope for screen readers', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        fixture.detectChanges();

        const compiled = fixture.nativeElement as HTMLElement;
        expect(compiled.querySelector('caption')?.textContent?.trim()).toBe('Registered users');
        const headers = compiled.querySelectorAll('th[scope="col"]');
        expect(headers.length).toBe(4);
    });

    it('removes a user from the list when delete succeeds', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));
        accountServiceSpy.delete.and.returnValue(of(undefined));

        fixture.detectChanges();
        component.deleteUser('1');

        expect(window.confirm).toHaveBeenCalledWith('Delete "Jane Doe"? This cannot be undone.');
        expect(accountServiceSpy.delete).toHaveBeenCalledWith('1');
        expect(component.users.length).toBe(1);
        expect(component.users[0].id).toBe('2');
    });

    it('uses loginName in the delete confirmation when displayName is missing', () => {
        const users = [{ id: '1', loginName: 'jdoe', displayName: '', dateOfBirth: '' }];
        accountServiceSpy.getAll.and.returnValue(of(users));
        accountServiceSpy.delete.and.returnValue(of(undefined));

        fixture.detectChanges();
        component.deleteUser('1');

        expect(window.confirm).toHaveBeenCalledWith('Delete "jdoe"? This cannot be undone.');
    });

    it('uses a generic label in the delete confirmation when displayName and loginName are missing', () => {
        const users = [{ id: '1', loginName: '', displayName: '', dateOfBirth: '' }];
        accountServiceSpy.getAll.and.returnValue(of(users));
        accountServiceSpy.delete.and.returnValue(of(undefined));

        fixture.detectChanges();
        component.deleteUser('1');

        expect(window.confirm).toHaveBeenCalledWith('Delete "this user"? This cannot be undone.');
    });

    it('does not delete when the user cancels the confirmation dialog', () => {
        (window.confirm as jasmine.Spy).and.returnValue(false);
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));

        fixture.detectChanges();
        component.deleteUser('1');

        expect(window.confirm).toHaveBeenCalled();
        expect(accountServiceSpy.delete).not.toHaveBeenCalled();
        expect(component.users.length).toBe(2);
        expect(component.users[0].isDeleting).toBeUndefined();
    });

    it('sets isDeleting while delete is in flight', () => {
        const deleteSubject = new Subject<void>();
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));
        accountServiceSpy.delete.and.returnValue(deleteSubject.asObservable());

        fixture.detectChanges();
        const user = component.users.find(x => x.id === '1');
        component.deleteUser('1');

        expect(user.isDeleting).toBe(true);

        deleteSubject.next();
        deleteSubject.complete();
    });

    it('marks the delete spinner as aria-hidden while delete is in flight', () => {
        const deleteSubject = new Subject<void>();
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));
        accountServiceSpy.delete.and.returnValue(deleteSubject.asObservable());

        fixture.detectChanges();
        component.deleteUser('1');
        fixture.detectChanges();

        const compiled = fixture.nativeElement as HTMLElement;
        const spinner = compiled.querySelector('.btn-delete-user .spinner-border-sm');
        expect(spinner?.getAttribute('aria-hidden')).toBe('true');

        deleteSubject.next();
        deleteSubject.complete();
    });

    it('sets aria-busy on the delete button while delete is in flight', () => {
        const deleteSubject = new Subject<void>();
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));
        accountServiceSpy.delete.and.returnValue(deleteSubject.asObservable());

        fixture.detectChanges();
        component.deleteUser('1');
        fixture.detectChanges();

        const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('.btn-delete-user');
        expect(buttons[0].getAttribute('aria-busy')).toBe('true');
        expect(buttons[1].hasAttribute('aria-busy')).toBe(false);
    });

    it('clears aria-busy on the delete button when delete fails', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));
        accountServiceSpy.delete.and.returnValue(throwError(() => new Error('Server error')));

        fixture.detectChanges();
        component.deleteUser('1');
        fixture.detectChanges();

        const button = (fixture.nativeElement as HTMLElement).querySelector('.btn-delete-user');
        expect(button?.hasAttribute('aria-busy')).toBe(false);
    });

    it('does nothing when delete is called before users load', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers));

        component.deleteUser('1');

        expect(accountServiceSpy.delete).not.toHaveBeenCalled();
    });

    it('does nothing when delete is called for an unknown id', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));

        fixture.detectChanges();
        component.deleteUser('missing');

        expect(accountServiceSpy.delete).not.toHaveBeenCalled();
    });

    it('resets isDeleting when delete fails', () => {
        accountServiceSpy.getAll.and.returnValue(of(sampleUsers.map(user => ({ ...user }))));
        accountServiceSpy.delete.and.returnValue(throwError(() => new Error('Server error')));

        fixture.detectChanges();
        const user = component.users.find(x => x.id === '1');
        component.deleteUser('1');

        expect(user.isDeleting).toBe(false);
        expect(component.users.length).toBe(2);
    });
});
