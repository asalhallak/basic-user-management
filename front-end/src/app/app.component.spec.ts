import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Component } from '@angular/core';
import { RouterTestingModule } from '@angular/router/testing';
import { BehaviorSubject } from 'rxjs';

import { User } from './models';
import { AccountService } from './services';
import { AppComponent } from './app.component';

@Component({ selector: 'alert', template: '' })
class AlertStubComponent {}

describe('AppComponent', () => {
    let component: AppComponent;
    let fixture: ComponentFixture<AppComponent>;
    let userSubject: BehaviorSubject<User>;
    let logoutSpy: jasmine.Spy;

    beforeEach(async () => {
        userSubject = new BehaviorSubject<User>(null);
        logoutSpy = jasmine.createSpy('logout');

        await TestBed.configureTestingModule({
            imports: [RouterTestingModule],
            declarations: [AppComponent, AlertStubComponent],
            providers: [
                {
                    provide: AccountService,
                    useValue: {
                        user: userSubject.asObservable(),
                        isLoggedIn: () => {
                            const user = userSubject.value;
                            const token = user?.token;
                            return typeof token === 'string' && token.length > 0;
                        },
                        logout: logoutSpy
                    }
                }
            ]
        }).compileComponents();
    });

    it('subscribes to AccountService.user and updates the local user', () => {
        const session = { userName: 'admin', token: 'jwt-token' } as User;

        fixture = TestBed.createComponent(AppComponent);
        component = fixture.componentInstance;

        userSubject.next(session);

        expect(component.user).toBe(session);
    });

    it('shows the navbar when a session exists', () => {
        userSubject.next({ userName: 'admin', token: 'jwt-token' } as User);

        fixture = TestBed.createComponent(AppComponent);
        fixture.detectChanges();

        const navbar = fixture.nativeElement.querySelector('nav.navbar');
        expect(navbar).toBeTruthy();
        expect(navbar.getAttribute('aria-label')).toBe('Main navigation');
        expect(fixture.nativeElement.querySelector('a[aria-label="Go to home page"]')).toBeTruthy();
        expect(fixture.nativeElement.querySelector('a[aria-label="Go to users list"]')).toBeTruthy();
        expect(fixture.nativeElement.querySelector('button[aria-label="Log out"]')).toBeTruthy();
    });

    it('exposes a main landmark for primary page content', () => {
        fixture = TestBed.createComponent(AppComponent);
        fixture.detectChanges();

        const main = fixture.nativeElement.querySelector('.app-container[role="main"]');
        expect(main).toBeTruthy();
        expect(main.id).toBe('main-content');
    });

    it('provides a skip link that targets the main content landmark', () => {
        fixture = TestBed.createComponent(AppComponent);
        fixture.detectChanges();

        const skip = fixture.nativeElement.querySelector('a[href="#main-content"]');
        expect(skip).toBeTruthy();
        expect(skip.textContent.trim()).toBe('Skip to main content');
        expect(skip.classList.contains('sr-only')).toBe(true);
        expect(skip.classList.contains('sr-only-focusable')).toBe(true);
    });

    it('hides the navbar when logged out', () => {
        userSubject.next(null);

        fixture = TestBed.createComponent(AppComponent);
        fixture.detectChanges();

        expect(fixture.nativeElement.querySelector('nav.navbar')).toBeNull();
    });

    it('hides the navbar when session has an empty token', () => {
        userSubject.next({ userName: 'admin', token: '' } as User);

        fixture = TestBed.createComponent(AppComponent);
        fixture.detectChanges();

        expect(fixture.nativeElement.querySelector('nav.navbar')).toBeNull();
    });

    it('delegates logout to AccountService when the navbar button is clicked', () => {
        userSubject.next({ userName: 'admin', token: 'jwt-token' } as User);

        fixture = TestBed.createComponent(AppComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();

        fixture.nativeElement.querySelector('button[aria-label="Log out"]').click();

        expect(logoutSpy).toHaveBeenCalled();
    });
});
