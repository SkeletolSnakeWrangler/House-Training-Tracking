RPM_DIR = RPMS/noarch
RPM_FILE = $(shell ls -1 $(RPM_DIR)/*.rpm 2>/dev/null | head -1)

ARTIFACT_MD5 = $(shell md5sum RPMS/noarch | awk '{ print $$1 }')
ARTIFACT_SHA1 = $(shell sha1sum RPMS/noarch | awk '{ print $$1 }')
ARTIFACT_SHA256 = $(shell sha256sum RPMS/noarch | awk '{ print $$1 }')

image:
	podman stop house-training-tracking:local ||:
	podman rmi house-training-tracking:local -f ||:
	podman build -t house-training-tracking:local .

runc:
	podman stop house-training-tracking ||:
	podman rm  house-training-tracking||:
	podman run -p 8085:8200 -v /home/cduncan/Projects/house/house-training-tracking/training.db:/app/data/training.db:z -e ASPNETCORE_ENVIRONMENT=Production house-training-tracking:local

rpm:
	rpmbuild --define 'dist .el9_5' --define '_topdir '`pwd` -bb house-training-tracking.spec

clean:
	- @rm -rf dist
	- @rm -rf BUILD
	- @rm -rf BUILDROOT
	- @rm -rf RPMS
	- @rm -rf SRPMS
	- @rm -rf SOURCES
	- @rm -rf src/*.egg-info
	- @rm -f .coverage
	- @rm -f coverage.xml
	- @find . -name '*.pyc' -delete
	- @find . -name '*.pyo' -delete
	- @find . -name '*.pyd' -delete

push-to-artifactory: rpm
	curl -s -X PUT --header "Authorization: Bearer $(DEPLOY_TOKEN)" --header "X-Checksum-MD5:$(ARTIFACT_MD5)" --header "X-Checksum-Sha1:$(ARTIFACT_SHA1)" --header "X-Checksum-Sha256:$(ARTIFACT_SHA256)" --data-binary @$(RPM_FILE) https://artifactory.lis.state.oh.us/artifactory/house-rpms/$(notdir $(RPM_FILE))

try-development:
	sudo systemctl stop house-training-tracking
	sudo rm /etc/systemd/system/house-training-tracking.service
	sudo systemctl daemon-reload
	podman container prune -f
	podman image prune -af
	rm -rf RPMS
	sudo dnf remove house-training-tracking -y
	make rpm
	sudo dnf install ./RPMS/noarch/house-training-tracking*.rpm -y

TAG = 0.11995

git-tag:
	git commit -am "working on tagging"
	git tag $(TAG)
	git push origin $(TAG)

setup-local-db:
	dotnet run --environment Development -- --seed

lint:
	dotnet build house-training-tracking.sln --verbosity normal --no-restore
	dotnet format house-training-tracking.sln --verify-no-changes --verbosity diagnostic

fixlint:
	dotnet format house-training-tracking.sln
