%define systemd_location /etc/systemd/system
%define sysconfig_location /etc/sysconfig
%define Version %(git describe --tags --abbrev=0)
%define cron_folder /etc/cron.d/
%define scripts_folder /usr/local/bin/

Name: house-training-tracking
Version: %{Version}
Release: 0
Summary: Systemd service for containerized .NET 8 WebAPI for House Training Tracking application

Vendor: Ohio Legislative Information Systems
License: Government
Group: Development/Libraries
BuildArch: noarch

Requires: podman
Requires: sqlite
Requires: systemd

%description
%{summary}

%install
mkdir -p %{buildroot}%{systemd_location}
mkdir -p %{buildroot}%{sysconfig_location}
mkdir -p %{buildroot}/%{cron_folder}
mkdir -p %{buildroot}/%{scripts_folder}

# Copy cron tasks
install -D -m 644 %{_topdir}/etc/cron.d/backup_database.cron %{buildroot}%{cron_folder}
install -D -m 755 %{_topdir}/etc/cron.d/scripts/backup_database.sh %{buildroot}%{scripts_folder}

cp %{_topdir}/etc/systemd/system/house-training-tracking.service %{buildroot}%{systemd_location}/house-training-tracking.service
sed -i 's/Environment=VERSION=.*/Environment=VERSION=%{Version}/' %{buildroot}%{systemd_location}/house-training-tracking.service

%post
podman login gitlab.lis.state.oh.us:5555 -u {{username}} -p {{password}}
systemctl daemon-reload

if [ "$1" = 1 ]; then
    systemctl enable house-training-tracking.service
    systemctl start house-training-tracking.service
else
    systemctl restart house-training-tracking.service
fi

podman container prune -f ||:
podman image prune -af ||:

%clean
rm -rf %{_sourcedir}/*
rm -rf %{_builddir}/*
rm -rf %{buildroot}/*
rm -rf %{_srcrpmdir}/*

%files
%{scripts_folder}/backup_database.sh
%{cron_folder}/backup_database.cron
%{systemd_location}/house-training-tracking.service
%defattr(-,root,root)

%changelog
